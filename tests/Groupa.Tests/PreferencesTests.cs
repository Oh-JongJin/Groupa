using System.Text.Json;
using JumpListLauncher.Helpers;
using JumpListLauncher.Models;

namespace Groupa.Tests;

public class PreferencesTests
{
    private static void AssertDefaults(Preferences prefs)
    {
        Assert.Equal("system", prefs.Theme);
        Assert.Equal("system", prefs.Language);
        Assert.False(prefs.BackgroundEnabled);
        Assert.False(prefs.HotkeyEnabled);
        Assert.False(prefs.RunInBackground);
        Assert.False(prefs.StartWithWindows);
        Assert.Equal("Ctrl+Shift", prefs.HotkeyModifiers);
        Assert.Equal("G", prefs.HotkeyKey);
        Assert.Equal("taskbar", prefs.PopupPosition);
        Assert.True(prefs.UpdateCheckEnabled);
    }

    internal static void AssertAreDefaults(Preferences prefs) => AssertDefaults(prefs);

    [Fact]
    public void ANewInstallHasTheseDefaults()
    {
        AssertDefaults(new Preferences());
    }

    [Fact]
    public void ValuesMissingFromTheFileKeepTheirDefaults()
    {
        AssertDefaults(JsonSerializer.Deserialize<Preferences>("{}")!);

        // A file written by an older version, before the hotkey, start-up and update settings existed
        var old = JsonSerializer.Deserialize<Preferences>("""{ "theme": "dark", "language": "ko" }""")!;
        Assert.Equal("dark", old.Theme);
        Assert.Equal("ko", old.Language);
        Assert.Equal("Ctrl+Shift", old.HotkeyModifiers);
        Assert.Equal("G", old.HotkeyKey);
        Assert.Equal("taskbar", old.PopupPosition);
        Assert.True(old.UpdateCheckEnabled);
        Assert.False(old.RunInBackground);
    }

    [Fact]
    public void ReadsEveryField()
    {
        var prefs = JsonSerializer.Deserialize<Preferences>("""
            {
              "theme": "light", "language": "en",
              "background_enabled": true, "hotkey_enabled": true, "start_with_windows": true,
              "hotkey_modifiers": "Ctrl+Alt", "hotkey_key": "D1",
              "popup_position": "cursor", "update_check_enabled": false,
              "something_newer": 1
            }
            """)!;

        Assert.Equal("light", prefs.Theme);
        Assert.Equal("en", prefs.Language);
        Assert.True(prefs.BackgroundEnabled);
        Assert.True(prefs.HotkeyEnabled);
        Assert.True(prefs.StartWithWindows);
        Assert.Equal("Ctrl+Alt", prefs.HotkeyModifiers);
        Assert.Equal("D1", prefs.HotkeyKey);
        Assert.Equal("cursor", prefs.PopupPosition);
        Assert.False(prefs.UpdateCheckEnabled);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)] // the hotkey needs the app to stay running
    [InlineData(true, true, true)]
    public void TheHotkeyImpliesBackgroundMode(bool background, bool hotkey, bool expected)
    {
        var prefs = new Preferences { BackgroundEnabled = background, HotkeyEnabled = hotkey };
        Assert.Equal(expected, prefs.RunInBackground);
    }

    [Fact]
    public void WritesTheseFieldNames()
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(new Preferences()));
        var names = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(new[]
        {
            "theme", "language", "background_enabled", "hotkey_enabled", "start_with_windows",
            "hotkey_modifiers", "hotkey_key", "popup_position", "update_check_enabled",
        }, names);
        Assert.DoesNotContain("RunInBackground", names); // derived, never stored
    }
}

[Collection(SharedStateCollection.Name)]
public class PreferencesHelperTests : TempDataTestBase
{
    [Fact]
    public void WithoutAFileEverythingIsDefault()
    {
        Assert.False(File.Exists(AppPaths.PreferencesPath));

        PreferencesTests.AssertAreDefaults(PreferencesHelper.Load());
        Assert.False(File.Exists(AppPaths.PreferencesPath)); // reading never writes
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "theme": 5 }""")]
    [InlineData("null")]
    public void ABrokenFileFallsBackToDefaultsAndIsLeftAlone(string content)
    {
        File.WriteAllText(AppPaths.PreferencesPath, content);

        PreferencesTests.AssertAreDefaults(PreferencesHelper.Load());
        Assert.Equal(content, File.ReadAllText(AppPaths.PreferencesPath));
    }

    [Fact]
    public void SavedPreferencesAreReadBack()
    {
        PreferencesHelper.Save(new Preferences
        {
            Theme = "dark", Language = "ko", HotkeyEnabled = true, StartWithWindows = true,
            HotkeyModifiers = "Ctrl+Alt", HotkeyKey = "F1", PopupPosition = "cursor", UpdateCheckEnabled = false,
        });
        PreferencesHelper.ResetCache();

        var prefs = PreferencesHelper.Load();
        Assert.Equal("dark", prefs.Theme);
        Assert.Equal("ko", prefs.Language);
        Assert.False(prefs.BackgroundEnabled);
        Assert.True(prefs.HotkeyEnabled);
        Assert.True(prefs.RunInBackground);
        Assert.True(prefs.StartWithWindows);
        Assert.Equal("Ctrl+Alt", prefs.HotkeyModifiers);
        Assert.Equal("F1", prefs.HotkeyKey);
        Assert.Equal("cursor", prefs.PopupPosition);
        Assert.False(prefs.UpdateCheckEnabled);
    }

    [Fact]
    public void TheHotkeyIsStoredAsReadableText()
    {
        PreferencesHelper.Save(new Preferences { HotkeyModifiers = "Ctrl+Shift" });

        // '+' is not written as +: the file is meant to be readable
        Assert.Contains("\"hotkey_modifiers\": \"Ctrl+Shift\"", File.ReadAllText(AppPaths.PreferencesPath));
    }

    [Fact]
    public void LoadedPreferencesAreKeptUntilSaved()
    {
        var first = PreferencesHelper.Load();
        File.WriteAllText(AppPaths.PreferencesPath, """{ "theme": "dark" }""");
        Assert.Same(first, PreferencesHelper.Load()); // the file is not read again

        var saved = new Preferences { Theme = "light" };
        PreferencesHelper.Save(saved);
        Assert.Same(saved, PreferencesHelper.Load());
    }

    [Theory]
    [InlineData("dark", true)]
    [InlineData("light", false)]
    public void AChosenThemeDoesNotFollowWindows(string theme, bool dark)
    {
        Assert.Equal(dark, PreferencesHelper.ResolveDarkMode(new Preferences { Theme = theme }));
    }
}

[Collection(SharedStateCollection.Name)]
public class AppPathsTests : TempDataTestBase
{
    [Fact]
    public void EveryFileIsInTheDataFolder()
    {
        Assert.Equal(Path.Combine(DataDir, "config.json"), AppPaths.ConfigPath);
        Assert.Equal(Path.Combine(DataDir, "preferences.json"), AppPaths.PreferencesPath);
        Assert.Equal(Path.Combine(DataDir, "update.json"), AppPaths.UpdateStatePath);
        Assert.Equal(Path.Combine(DataDir, "update"), AppPaths.UpdateDownloadDir);
        Assert.Equal(Path.Combine(DataDir, "error.log"), AppPaths.ErrorLogPath);
        Assert.Equal(Path.Combine(DataDir, "error.old.log"), AppPaths.ErrorLogOldPath);
    }

    [Fact]
    public void TestsNeverUseTheRealSettingsFolder()
    {
        var real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Groupa");

        Assert.False(AppPaths.ConfigPath.StartsWith(real + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        Assert.StartsWith(Path.GetTempPath(), AppPaths.ConfigPath, StringComparison.OrdinalIgnoreCase);
    }
}
