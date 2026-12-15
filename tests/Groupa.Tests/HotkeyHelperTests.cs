using JumpListLauncher.Helpers;
using JumpListLauncher.Models;

namespace Groupa.Tests;

public class HotkeyHelperTests
{
    private const uint Ctrl = HotkeyHelper.MOD_CTRL;
    private const uint Alt = HotkeyHelper.MOD_ALT;
    private const uint Shift = HotkeyHelper.MOD_SHIFT;
    private const uint Win = HotkeyHelper.MOD_WIN;

    [Theory]
    [InlineData("Ctrl+Shift", Ctrl | Shift)]
    [InlineData("Shift+Ctrl", Ctrl | Shift)]
    [InlineData(" ctrl + ALT ", Ctrl | Alt)]
    [InlineData("Win", Win)]
    [InlineData("Ctrl+Alt+Shift+Win", Ctrl | Alt | Shift | Win)]
    [InlineData("", 0u)]
    [InlineData("Cmd", 0u)] // a modifier only the Mac knows
    [InlineData(null, 0u)]
    public void ParsesModifiers(string? modifiers, uint expected)
    {
        Assert.Equal(expected, HotkeyHelper.ParseModifiers(modifiers!));
    }

    [Theory]
    [InlineData("G", 0x47)]
    [InlineData("g", 0x47)]
    [InlineData(" G ", 0x47)]
    [InlineData("D1", 0x31)]
    [InlineData("D0", 0x30)]
    [InlineData("1", 0x31)] // a lone digit is that digit key
    [InlineData("0", 0x30)]
    [InlineData("Space", 0x20)]
    [InlineData("F1", 0x70)]
    [InlineData("F12", 0x7B)]
    [InlineData("Tab", 0x09)]
    [InlineData("Enter", 0x0D)]
    [InlineData("Left", 0x25)]
    public void ParsesKeyNames(string key, uint expectedVirtualKey)
    {
        Assert.True(HotkeyHelper.TryParseKey(key, out var vk));
        Assert.Equal(expectedVirtualKey, vk);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("NoSuchKey")]
    [InlineData("None")]
    [InlineData("ImeProcessed")]
    [InlineData("DeadCharProcessed")]
    [InlineData("System")]
    [InlineData("65")] // not read as the numeric value of a key
    [InlineData("-1")]
    [InlineData("G,F1")] // not read as a combination of keys
    public void RejectsNamesThatAreNotKeys(string? key)
    {
        Assert.False(HotkeyHelper.TryParseKey(key!, out var vk));
        Assert.Equal(0u, vk);
    }

    [Fact]
    public void EveryKeyNameThePreferencesOfferCanBeParsed()
    {
        var letters = Enumerable.Range('A', 26).Select(c => ((char)c).ToString());
        var names = letters
            .Concat(Enumerable.Range(0, 10).Select(n => $"D{n}"))
            .Concat(Enumerable.Range(1, 12).Select(n => $"F{n}"))
            .Append("Space");

        var seen = new HashSet<uint>();
        foreach (var name in names)
        {
            Assert.True(HotkeyHelper.TryParseKey(name, out var vk), name);
            Assert.True(seen.Add(vk), $"{name} shares a key code with another name");
        }
    }

    [Theory]
    // fine
    [InlineData("Ctrl+Shift", "G", HotkeyRisk.None)]
    [InlineData("ctrl+shift", "g", HotkeyRisk.None)]
    [InlineData("Ctrl+Alt", "G", HotkeyRisk.None)]
    [InlineData("Alt", "G", HotkeyRisk.None)]
    [InlineData("Win", "E", HotkeyRisk.None)]
    [InlineData("Ctrl", "F5", HotkeyRisk.None)]
    [InlineData("Ctrl", "D1", HotkeyRisk.None)]
    [InlineData("", "F5", HotkeyRisk.None)] // function keys are not typing
    [InlineData("Shift", "F5", HotkeyRisk.None)]
    // typing and selecting text
    [InlineData("", "G", HotkeyRisk.Typing)]
    [InlineData("Shift", "G", HotkeyRisk.Typing)]
    [InlineData("", "1", HotkeyRisk.Typing)]
    [InlineData("Shift", "D2", HotkeyRisk.Typing)]
    [InlineData("", "Space", HotkeyRisk.Typing)]
    [InlineData("", "Tab", HotkeyRisk.Typing)]
    [InlineData("Shift", "Left", HotkeyRisk.Typing)]
    // shortcuts of Windows and most apps
    [InlineData("Ctrl", "C", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl", "Z", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl", "Tab", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl", "F4", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl", "Left", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl+Shift", "Escape", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl+Shift", "Z", HotkeyRisk.CommonShortcut)]
    [InlineData("Ctrl+Shift", "T", HotkeyRisk.CommonShortcut)]
    [InlineData("Alt", "F4", HotkeyRisk.CommonShortcut)]
    [InlineData("Alt", "Tab", HotkeyRisk.CommonShortcut)]
    [InlineData("Alt", "Space", HotkeyRisk.CommonShortcut)]
    [InlineData("Alt", "Enter", HotkeyRisk.CommonShortcut)]
    [InlineData("Alt+Shift", "Tab", HotkeyRisk.CommonShortcut)]
    // a key that cannot be registered at all is not rated
    [InlineData("", "NoSuchKey", HotkeyRisk.None)]
    [InlineData("Ctrl", "", HotkeyRisk.None)]
    public void RatesRiskyCombinations(string modifiers, string key, HotkeyRisk expected)
    {
        Assert.Equal(expected, HotkeyHelper.GetRisk(modifiers, key));
    }

    [Fact]
    public void TheDefaultHotkeyIsUsableAndNotRisky()
    {
        var prefs = new Preferences();

        Assert.True(HotkeyHelper.TryParseKey(prefs.HotkeyKey, out _));
        Assert.NotEqual(0u, HotkeyHelper.ParseModifiers(prefs.HotkeyModifiers));
        Assert.Equal(HotkeyRisk.None, HotkeyHelper.GetRisk(prefs.HotkeyModifiers, prefs.HotkeyKey));
    }

    [Theory]
    [InlineData("Ctrl+Shift", "G", "Ctrl+Shift+G")]
    [InlineData("Win", "Space", "Win+Space")]
    [InlineData("", "F5", "F5")]
    [InlineData(null, "F5", "F5")]
    public void FormatsForDisplay(string? modifiers, string key, string expected)
    {
        Assert.Equal(expected, HotkeyHelper.FormatHotkey(modifiers!, key));
    }
}
