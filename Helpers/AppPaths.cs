using System;
using System.IO;

namespace JumpListLauncher.Helpers;

public static class AppPaths
{
    // Created (and old files next to the exe moved in) the first time a path is asked for
    private static readonly Lazy<string> _defaultDir = new(PrepareDefaultDir);

    /// <summary>
    /// Tests point this at a temporary folder, so they never read or write the real settings.
    /// While it is set, %LOCALAPPDATA%\Groupa is neither created nor touched.
    /// </summary>
    internal static string? DirectoryOverride { get; set; }

    private static string DataDir => DirectoryOverride ?? _defaultDir.Value;

    public static string ConfigPath => Path.Combine(DataDir, "config.json");
    public static string PreferencesPath => Path.Combine(DataDir, "preferences.json");
    /// <summary>Result of the last update check (latest release, when to check next).</summary>
    public static string UpdateStatePath => Path.Combine(DataDir, "update.json");
    /// <summary>Scratch folder for a downloaded update; removed again afterwards.</summary>
    public static string UpdateDownloadDir => Path.Combine(DataDir, "update");
    /// <summary>Unexpected errors (see CrashHandler); stays on this PC.</summary>
    public static string ErrorLogPath => Path.Combine(DataDir, "error.log");
    public static string ErrorLogOldPath => Path.Combine(DataDir, "error.old.log");

    private static string PrepareDefaultDir()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Groupa");

        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        // Migrate: if config exists next to exe, move to AppData
        MigrateIfNeeded(dir, "config.json");
        MigrateIfNeeded(dir, "preferences.json");
        return dir;
    }

    private static void MigrateIfNeeded(string dir, string fileName)
    {
        var oldPath = Path.Combine(AppContext.BaseDirectory, fileName);
        var newPath = Path.Combine(dir, fileName);

        if (File.Exists(oldPath) && !File.Exists(newPath))
        {
            try { File.Move(oldPath, newPath); } catch { }
        }
    }
}
