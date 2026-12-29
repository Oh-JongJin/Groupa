using System;
using System.Runtime.InteropServices;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Tells the open popup that something outside it is being dragged. The popup closes when it loses the
/// focus, but dragging a taskbar button gives the focus to nobody: the popup stayed open over the place
/// its own button had just been dragged away from.
/// A low-level mouse hook, in place only while a popup is on screen. It only watches: every mouse event
/// is passed on untouched. A click needs nothing from here (it moves the focus, or does nothing at all).
/// </summary>
internal static class OutsideDragWatcher
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207, WM_MBUTTONUP = 0x0208;
    private const int SM_CXDRAG = 68, SM_CYDRAG = 69;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT pt);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT pt);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    private static IntPtr _hook;
    private static LowLevelMouseProc? _proc; // keep the delegate alive while hooked
    private static object? _owner;
    private static Action? _onDrag;
    private static readonly Press Current = new();

    /// <summary>Starts watching for <paramref name="owner"/>; <paramref name="onDrag"/> runs once per drag.</summary>
    /// <returns>False if the hook could not be put in place: the popup then stays open during such a drag.</returns>
    public static bool Start(object owner, Action onDrag)
    {
        _owner = owner;
        _onDrag = onDrag;
        Current.Up();
        if (_hook != IntPtr.Zero) return true;

        _proc = HookProc;
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_hook != IntPtr.Zero) return true;
        _proc = null;
        _owner = null;
        _onDrag = null;
        return false;
    }

    /// <summary>Stops watching, unless another popup has taken over in the meantime.</summary>
    public static void Stop(object owner)
    {
        if (!ReferenceEquals(_owner, owner)) return;
        _owner = null;
        _onDrag = null;
        Current.Up();
        if (_hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _proc = null;
    }

    // Runs on the thread that started the hook (the UI thread), for every mouse event while a popup is
    // open: keep it short.
    private static IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                switch (wParam.ToInt32())
                {
                    case WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN:
                    {
                        var at = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam).pt;
                        Current.Down(at.x, at.y, outside: !IsOverOwnWindow());
                        break;
                    }
                    case WM_LBUTTONUP or WM_RBUTTONUP or WM_MBUTTONUP:
                        Current.Up();
                        break;
                    case WM_MOUSEMOVE when Current.IsArmed:
                    {
                        var at = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam).pt;
                        if (Current.Moved(at.x, at.y, GetSystemMetrics(SM_CXDRAG), GetSystemMetrics(SM_CYDRAG)))
                            _onDrag?.Invoke();
                        break;
                    }
                }
            }
            catch { }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    /// <summary>The cursor is over a window of this process: the popup, its menus and tooltips.</summary>
    private static bool IsOverOwnWindow()
    {
        if (!GetCursorPos(out var cursor)) return false;
        var hwnd = WindowFromPoint(cursor);
        if (hwnd == IntPtr.Zero) return false;
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid == (uint)Environment.ProcessId;
    }

    /// <summary>One press of a mouse button: where it began, and whether it has become a drag.</summary>
    internal sealed class Press
    {
        private bool _armed;
        private int _x, _y;

        /// <summary>A button is held that went down outside the popup and has not moved far yet.</summary>
        public bool IsArmed => _armed;

        /// <summary>A button went down. A press that begins on the popup is the popup's own business.</summary>
        public void Down(int x, int y, bool outside)
        {
            _armed = outside;
            _x = x;
            _y = y;
        }

        public void Up() => _armed = false;

        /// <summary>
        /// The mouse moved. True once per press, when a press that began outside has moved further than
        /// the system's drag distance: until then it may still become a click.
        /// </summary>
        public bool Moved(int x, int y, int dragX, int dragY)
        {
            if (!_armed) return false;
            if (Math.Abs(x - _x) <= Math.Max(dragX, 1) && Math.Abs(y - _y) <= Math.Max(dragY, 1)) return false;
            _armed = false;
            return true;
        }
    }
}
