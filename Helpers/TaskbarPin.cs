using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Whether this exe is pinned to the taskbar, i.e. a shortcut in the user's "User Pinned\TaskBar"
/// folder points at it. Without a pin the popup shouldn't add a temporary taskbar button, and there is
/// no button to place the popup above. The result is cached until the folder changes (pin/unpin).
/// Call on an STA thread (the UI thread): resolving shortcuts uses the ShellLink COM object.
/// </summary>
public static class TaskbarPin
{
    private static DateTime _stamp;
    private static bool _pinned;

    private static string PinFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

    public static bool IsPinned()
    {
        try
        {
            var dir = PinFolder;
            if (!Directory.Exists(dir)) return false;

            var stamp = Directory.GetLastWriteTimeUtc(dir);
            if (stamp == _stamp) return _pinned;

            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return true;
            exe = Path.GetFullPath(exe);

            bool found = false;
            foreach (var lnk in Directory.EnumerateFiles(dir, "*.lnk"))
            {
                var target = ResolveShortcut(lnk);
                if (!string.IsNullOrEmpty(target) &&
                    string.Equals(Path.GetFullPath(target), exe, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    break;
                }
            }

            _stamp = stamp;
            _pinned = found;
            return found;
        }
        catch
        {
            return true; // unknown: keep the pinned behavior (taskbar button shown)
        }
    }

    private static string? ResolveShortcut(string lnkPath)
    {
        object? link = null;
        try
        {
            link = new ShellLink();
            ((IPersistFile)link).Load(lnkPath, 0 /* STGM_READ */);
            var sb = new StringBuilder(1024);
            ((IShellLinkW)link).GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
            return sb.Length > 0 ? sb.ToString() : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (link != null) Marshal.ReleaseComObject(link);
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    // Only GetPath (the first method of the interface) is called, so the rest of the vtable is omitted.
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
    }
}
