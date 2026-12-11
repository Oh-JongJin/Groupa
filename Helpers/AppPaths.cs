using System;
using System.IO;

namespace JumpListLauncher.Helpers;

public static class AppPaths
{
    private static readonly string _dataDir;

    static AppPaths()
    {
        _dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Groupa");

        if (!Directory.Exists(_dataDir))
            Directory.CreateDirectory(_dataDir);

        // Migrate: if config exists next to exe, move to AppData
        MigrateIfNeeded("config.json");
        MigrateIfNeeded("preferences.json");
    }

    public static string ConfigPath => Path.Combine(_dataDir, "config.json");
    public static string PreferencesPath => Path.Combine(_dataDir, "preferences.json");
    /// <summary>Result of the last update check (latest release, when to check next).</summary>
    public static string UpdateStatePath => Path.Combine(_dataDir, "update.json");
    /// <summary>Scratch folder for a downloaded update; removed again afterwards.</summary>
    public static string UpdateDownloadDir => Path.Combine(_dataDir, "update");
    /// <summary>Unexpected errors (see CrashHandler); stays on this PC.</summary>
    public static string ErrorLogPath => Path.Combine(_dataDir, "error.log");
    public static string ErrorLogOldPath => Path.Combine(_dataDir, "error.old.log");

    private static void MigrateIfNeeded(string fileName)
    {
        var oldPath = Path.Combine(AppContext.BaseDirectory, fileName);
        var newPath = Path.Combine(_dataDir, fileName);

        if (File.Exists(oldPath) && !File.Exists(newPath))
        {
            try { File.Move(oldPath, newPath); } catch { }
        }
    }
}
