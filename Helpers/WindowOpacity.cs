using System;
using System.Runtime.InteropServices;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Opacity of a whole window, backdrop and frame included (a WPF Opacity only reaches the content).
/// </summary>
internal static class WindowOpacity
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_LAYERED = 0x80000;
    private const uint LWA_ALPHA = 0x2;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    private const int WM_STYLECHANGING = 0x007C;

    /// <summary>
    /// For the window's message hook. WPF takes the layered style off again every time the extended style
    /// changes, unless the window was made with AllowsTransparency (which would cost it the system backdrop
    /// and hardware rendering). While <paramref name="layered"/>, keep the style and keep WPF from seeing
    /// the change: it goes on drawing as for any window, and Windows blends the result.
    /// </summary>
    /// <returns>True: handled, WPF must not get the message.</returns>
    public static bool KeepLayered(int msg, IntPtr wParam, IntPtr lParam, bool layered)
    {
        if (!layered || msg != WM_STYLECHANGING || lParam == IntPtr.Zero) return false;
        if (unchecked((int)wParam.ToInt64()) != GWL_EXSTYLE) return false;

        // STYLESTRUCT { DWORD styleOld; DWORD styleNew; }
        int styleNew = Marshal.ReadInt32(lParam, 4);
        Marshal.WriteInt32(lParam, 4, styleNew | WS_EX_LAYERED);
        return true;
    }

    /// <summary>Set the opacity (0–1). Makes the window a layered one if it isn't.</summary>
    public static bool Set(IntPtr hwnd, double opacity)
    {
        if (hwnd == IntPtr.Zero) return false;
        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        if ((style & WS_EX_LAYERED) == 0)
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_LAYERED));
        byte alpha = (byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255);
        return SetLayeredWindowAttributes(hwnd, 0, alpha, LWA_ALPHA);
    }
}
