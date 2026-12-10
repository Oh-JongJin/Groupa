using Microsoft.Win32;

namespace JumpListLauncher.Helpers;

/// <summary>
/// "Start with Windows": a per-user Run entry that starts the exe with <see cref="StartupArg"/>, which
/// makes it go resident (tray, hotkey) without opening the popup. Only meaningful in background mode.
/// </summary>
public static class Autostart
{
    /// <summary>Command line argument of the Run entry: start resident, don't show the popup.</summary>
    public const string StartupArg = "--startup";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Where Task Manager / Settings > Startup apps record that the user switched an entry off
    private const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ValueName = "Groupa";

    private static string Command => $"\"{UpdateInstaller.ExePath}\" {StartupArg}";

    /// <summary>
    /// The Run entry exists (for any path) and Windows hasn't been told to skip it.
    /// </summary>
    public static bool IsEnabled()
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            if (run?.GetValue(ValueName) is not string command || command.Length == 0) return false;
            return !IsDisabledInWindows();
        }
        catch
        {
            return false;
        }
    }

    // StartupApproved value: first byte even (02, 06) = enabled, odd (03, 07) = disabled by the user
    private static bool IsDisabledInWindows()
    {
        try
        {
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath);
            return approved?.GetValue(ValueName) is byte[] { Length: > 0 } data && (data[0] & 1) == 1;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// The user turned the option on or off: write or remove the Run entry. Turning it on also clears a
    /// "disabled" mark left by Task Manager, since the user has just asked for it here.
    /// </summary>
    public static bool Set(bool enabled)
    {
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (enabled)
            {
                run.SetValue(ValueName, Command, RegistryValueKind.String);
                try
                {
                    using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);
                    approved?.DeleteValue(ValueName, throwOnMissingValue: false);
                }
                catch { }
            }
            else
            {
                run.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Called on start while the option is on: point the entry at this exe again if the exe was moved.
    /// A missing entry is left alone (the user or a cleanup tool removed it on purpose).
    /// </summary>
    public static void RepairPath()
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (run?.GetValue(ValueName) is string command && command != Command)
                run.SetValue(ValueName, Command, RegistryValueKind.String);
        }
        catch { }
    }
}
