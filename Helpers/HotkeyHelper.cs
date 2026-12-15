using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace JumpListLauncher.Helpers;

/// <summary>Why a key combination is a poor choice for a global hotkey (it still can be registered).</summary>
public enum HotkeyRisk
{
    None,
    /// <summary>Used for typing or selecting text (Shift+A, Shift+Left…): registering it breaks that everywhere.</summary>
    Typing,
    /// <summary>A shortcut most apps or Windows itself use (Ctrl+C, Alt+F4…): registering it takes it away from them.</summary>
    CommonShortcut,
}

public static class HotkeyHelper
{
    private const int WM_HOTKEY = 0x0312;
    public const int HOTKEY_ID = 9000;
    private const int PROBE_ID = 9001;

    // Modifiers
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CTRL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;
    public const uint MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private static IntPtr _hwnd;
    private static HwndSource? _source;
    private static Action? _callback;
    private static uint _mod;
    private static uint _vk;
    private static bool _registered;
    private static bool _suspended;

    /// <summary>
    /// Register a global hotkey using a lightweight pure HwndSource (no WPF Window needed).
    /// Returns false if the key name is unknown or the combination is taken by another program.
    /// </summary>
    public static bool Register(string modifiers, string key, Action onHotkey)
    {
        Unregister();

        if (!TryParseKey(key, out uint vk)) return false;
        uint mod = ParseModifiers(modifiers);

        _callback = onHotkey;

        try
        {
            var parameters = new HwndSourceParameters("Groupa_HotkeyListener")
            {
                Width = 0,
                Height = 0,
                WindowStyle = 0x800000 // Basic non-visible window style
            };
            _source = new HwndSource(parameters);
            _hwnd = _source.Handle;
            _source.AddHook(WndProc);

            _mod = mod;
            _vk = vk;
            _registered = RegisterOnWindow();
            return _registered;
        }
        catch
        {
            return false;
        }
    }

    private static bool RegisterOnWindow()
    {
        // Try with MOD_NOREPEAT first; fall back for environments that don't support it
        return RegisterHotKey(_hwnd, HOTKEY_ID, _mod | MOD_NOREPEAT, _vk)
            || RegisterHotKey(_hwnd, HOTKEY_ID, _mod, _vk);
    }

    public static void Unregister()
    {
        _registered = false;
        _suspended = false;

        if (_source != null)
        {
            try { _source.RemoveHook(WndProc); } catch { }
            try { _source.Dispose(); } catch { }
            _source = null;
        }
        if (_hwnd != IntPtr.Zero)
        {
            try { UnregisterHotKey(_hwnd, HOTKEY_ID); } catch { }
            _hwnd = IntPtr.Zero;
        }
    }

    /// <summary>
    /// Give the hotkey up for a moment, e.g. while the user is pressing a new combination in the
    /// preferences window: a registered hotkey never reaches the focused window, it would just fire.
    /// </summary>
    public static void Suspend()
    {
        if (!_registered || _suspended || _hwnd == IntPtr.Zero) return;
        try { UnregisterHotKey(_hwnd, HOTKEY_ID); } catch { }
        _suspended = true;
    }

    /// <summary>Take the hotkey back after <see cref="Suspend"/>. No-op if it wasn't suspended.</summary>
    public static void Resume()
    {
        if (!_suspended) return;
        _suspended = false;
        if (_hwnd == IntPtr.Zero) return;
        try { _registered = RegisterOnWindow(); } catch { _registered = false; }
    }

    /// <summary>
    /// Whether this combination could be registered right now: it is ours already, or nobody holds it.
    /// </summary>
    public static bool IsAvailable(string modifiers, string key)
    {
        if (!TryParseKey(key, out uint vk)) return false;
        uint mod = ParseModifiers(modifiers);

        if (_registered && !_suspended && mod == _mod && vk == _vk) return true;

        try
        {
            if (!RegisterHotKey(IntPtr.Zero, PROBE_ID, mod, vk)) return false;
            UnregisterHotKey(IntPtr.Zero, PROBE_ID);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            _callback?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public static uint ParseModifiers(string modifiers)
    {
        uint mod = 0;
        var upper = (modifiers ?? "").ToUpperInvariant();
        if (upper.Contains("CTRL")) mod |= MOD_CTRL;
        if (upper.Contains("ALT")) mod |= MOD_ALT;
        if (upper.Contains("SHIFT")) mod |= MOD_SHIFT;
        if (upper.Contains("WIN")) mod |= MOD_WIN;
        return mod;
    }

    /// <summary>"G", "F1", "D1", "Space"… (WPF key names), or a single character such as "1".</summary>
    private static bool TryParseWpfKey(string key, out Key wpfKey)
    {
        wpfKey = Key.None;
        if (string.IsNullOrWhiteSpace(key)) return false;
        key = key.Trim();

        // A lone digit is that digit key. Enum.TryParse would read "1" as the enum's numeric value.
        if (key.Length == 1 && char.IsAsciiDigit(key[0]))
        {
            wpfKey = Key.D0 + (key[0] - '0');
            return true;
        }

        // Letters and digits only: Enum.TryParse would also take "G,F1" and combine the two values
        // into a third, unrelated key.
        if (char.IsAsciiLetter(key[0]) && key.All(char.IsAsciiLetterOrDigit)
            && Enum.TryParse(key, true, out Key parsed) && Enum.IsDefined(parsed)
            && parsed is not (Key.None or Key.ImeProcessed or Key.DeadCharProcessed or Key.System))
        {
            wpfKey = parsed;
            return true;
        }
        return false;
    }

    public static bool TryParseKey(string key, out uint vk)
    {
        vk = 0;
        if (!TryParseWpfKey(key, out var wpfKey)) return false;
        vk = (uint)KeyInterop.VirtualKeyFromKey(wpfKey);
        return vk != 0;
    }

    /// <summary>
    /// Combinations that register fine but take a key away from typing or from shortcuts used everywhere.
    /// </summary>
    public static HotkeyRisk GetRisk(string modifiers, string key)
    {
        if (!TryParseWpfKey(key, out var k)) return HotkeyRisk.None;
        uint mod = ParseModifiers(modifiers);

        bool functionKey = k >= Key.F1 && k <= Key.F24;
        bool letter = k >= Key.A && k <= Key.Z;

        // No modifier or Shift alone: letters, digits, symbols, Tab, arrows (selection)… all of typing
        if ((mod == 0 || mod == MOD_SHIFT) && !functionKey)
            return HotkeyRisk.Typing;

        bool common = mod switch
        {
            MOD_CTRL => letter || k is Key.Tab or Key.Escape or Key.F4 or Key.Insert or Key.Home or Key.End
                or Key.Left or Key.Right or Key.Back or Key.Delete,
            MOD_CTRL | MOD_SHIFT => k is Key.Escape or Key.Tab or Key.C or Key.V or Key.Z or Key.T or Key.N or Key.S,
            MOD_ALT => k is Key.F4 or Key.Tab or Key.Space or Key.Escape or Key.Return or Key.Left or Key.Right,
            MOD_ALT | MOD_SHIFT => k is Key.Tab,
            _ => false
        };
        return common ? HotkeyRisk.CommonShortcut : HotkeyRisk.None;
    }

    /// <summary>
    /// Format a hotkey display string like "Ctrl+Shift+G"
    /// </summary>
    public static string FormatHotkey(string modifiers, string key)
    {
        return string.IsNullOrEmpty(modifiers) ? key : $"{modifiers}+{key}";
    }
}
