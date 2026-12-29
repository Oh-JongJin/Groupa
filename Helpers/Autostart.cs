using System.IO;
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

    /// <summary>
    /// Tests point this at a throwaway key under HKCU, so they never read or write the real startup entry.
    /// </summary>
    internal static string? KeyRootOverride { get; set; }

    private static string RunKeyPath => KeyRootOverride is { } root
        ? root + @"\Run"
        : @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Where Task Manager / Settings > Startup apps record that the user switched an entry off
    private static string ApprovedKeyPath => KeyRootOverride is { } root
        ? root + @"\StartupApproved\Run"
        : @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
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

    /// <summary>
    /// Called by a second instance once it has handed its request to the resident one (Program.Main).
    /// Groupa keeps running when its exe is moved to another folder, and starting it from the new place
    /// only reaches that running instance, which still knows the old path: <see cref="RepairPath"/> never
    /// runs for the new one. The entry would keep pointing at a file that is gone, and Groupa would not
    /// start at the next sign-in. This exe is where the user starts Groupa from now: point the entry here.
    /// An entry whose exe still exists is left alone (this is then a second copy, not the moved one).
    /// </summary>
    public static void RepairAfterMove()
    {
        try
        {
            string? current;
            using (var run = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                current = run?.GetValue(ValueName) as string;
            // Nearly always false, and decided without loading anything else: this process is about to exit
            if (!IsLeftBehind(current, UpdateInstaller.ExePath, File.Exists)) return;

            // The option was turned off outside the preferences window: the next sign-in removes the entry
            var prefs = PreferencesHelper.Load();
            if (!(prefs.RunInBackground && prefs.StartWithWindows)) return;

            using var writable = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            writable?.SetValue(ValueName, Command, RegistryValueKind.String);
        }
        catch { }
    }

    /// <summary>The entry starts an exe that is no longer there, and that exe is not this one.</summary>
    internal static bool IsLeftBehind(string? command, string thisExe, Func<string, bool> exists)
    {
        var exe = ExeOf(command);
        return exe != null && thisExe.Length > 0
            && !string.Equals(exe, thisExe, StringComparison.OrdinalIgnoreCase)
            && !exists(exe);
    }

    /// <summary>The exe a Run entry starts: the quoted path it begins with, the only form Groupa writes.</summary>
    internal static string? ExeOf(string? command)
    {
        if (command == null || command.Length < 3 || command[0] != '"') return null;
        int end = command.IndexOf('"', 1);
        return end > 1 ? command[1..end] : null;
    }
}
