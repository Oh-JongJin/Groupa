using System;
using System.Runtime.InteropServices;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Keeps the Win key from reaching Windows while the hotkey box of the preferences is waiting for a
/// combination. Otherwise the key opens the Start menu (or, with another key, Cast, the Explorer…) and
/// takes the keyboard away from the box in the middle of choosing.
/// A low-level keyboard hook, in place only while the box has the focus. It looks at the two Win keys
/// and passes every other key on untouched.
/// </summary>
internal static class WinKeyBlocker
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
    internal const int VK_LWIN = 0x5B, VK_RWIN = 0x5C;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private static IntPtr _hook;
    private static LowLevelKeyboardProc? _proc; // keep the delegate alive while hooked
    private static Action? _onWinKey;
    private static readonly HeldKeys Held = new();

    /// <summary>A Win key is being held, unseen by Windows and by WPF's keyboard state.</summary>
    public static bool IsWinDown => Held.Any;

    /// <summary>Starts keeping the Win keys back. <paramref name="onWinKey"/> runs when one goes down.</summary>
    /// <returns>False if the hook could not be put in place: the Win key then works as it always does.</returns>
    public static bool Start(Action onWinKey)
    {
        if (_hook != IntPtr.Zero) return true;
        Held.Clear();
        _onWinKey = onWinKey;
        _proc = HookProc;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hook != IntPtr.Zero) return true;
        _proc = null;
        _onWinKey = null;
        return false;
    }

    public static void Stop()
    {
        if (_hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _proc = null;
        _onWinKey = null;
        Held.Clear();
    }

    // Runs on the thread that started the hook (the UI thread) — keep it short.
    private static IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int message = wParam.ToInt32();
            bool down = message is WM_KEYDOWN or WM_SYSKEYDOWN;
            if (down || message is WM_KEYUP or WM_SYSKEYUP)
            {
                int vk = (int)Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam).vkCode;
                bool wasHeld = Held.Any;
                if (Held.KeepBack(vk, down))
                {
                    if (down && !wasHeld) _onWinKey?.Invoke();
                    return (IntPtr)1; // Windows never sees it: no Start menu, no Win+K
                }
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    /// <summary>Which of the two Win keys were kept back on their way down.</summary>
    internal sealed class HeldKeys
    {
        private bool _left, _right;

        public bool Any => _left || _right;

        public void Clear() => _left = _right = false;

        /// <summary>
        /// Whether to keep this key event from Windows. A Win key going down is kept back, and so is its
        /// release. A release whose press was not kept back (the key was already down when the hook
        /// started) is let through: swallowing it would leave Windows thinking the key is still held.
        /// </summary>
        public bool KeepBack(int vk, bool down)
        {
            if (vk != VK_LWIN && vk != VK_RWIN) return false;
            ref bool held = ref (vk == VK_LWIN ? ref _left : ref _right);
            if (down)
            {
                held = true;
                return true;
            }
            bool wasHeld = held;
            held = false;
            return wasHeld;
        }
    }
}
