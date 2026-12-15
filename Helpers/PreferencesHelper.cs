using System;
using System.IO;
using System.Text.Json;
using JumpListLauncher.Models;

namespace JumpListLauncher.Helpers;

public static class PreferencesHelper
{
    private static Preferences? _cached;

    /// <summary>Forget the loaded preferences, so the next <see cref="Load"/> reads the file again (tests).</summary>
    internal static void ResetCache() => _cached = null;

    public static Preferences Load()
    {
        if (_cached != null) return _cached;

        try
        {
            var path = AppPaths.PreferencesPath;
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                _cached = JsonSerializer.Deserialize<Preferences>(json) ?? new Preferences();
                return _cached;
            }
        }
        catch { }

        _cached = new Preferences();
        return _cached;
    }

    public static void Save(Preferences prefs)
    {
        _cached = prefs;
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        File.WriteAllText(AppPaths.PreferencesPath, JsonSerializer.Serialize(prefs, options));
    }

    /// <summary>
    /// Resolve theme: returns true if dark mode should be used.
    /// </summary>
    public static bool ResolveDarkMode(Preferences prefs)
    {
        return prefs.Theme switch
        {
            "dark" => true,
            "light" => false,
            _ => ThemeHelper.IsDarkMode() // "system"
        };
    }
}
