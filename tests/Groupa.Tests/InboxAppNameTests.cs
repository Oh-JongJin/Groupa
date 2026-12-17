using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>The names of the apps that come with Windows (Notepad, Calculator, ...) when English is picked.</summary>
[Collection(SharedStateCollection.Name)]
public class InboxAppNameTests : IDisposable
{
    private const string WinDir = @"C:\Windows";

    public void Dispose()
    {
        Strings.SetLanguage("system");
        IconExtractor.ClearDisplayNames();
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("calc.exe", "Calculator")]
    [InlineData("explorer.exe", "File Explorer")]
    [InlineData("notepad.exe", "Notepad")]
    [InlineData("mspaint.exe", "Paint")]
    [InlineData("SnippingTool.exe", "Snipping Tool")]
    public void EachInboxAppHasAnEnglishName(string file, string expected)
    {
        Assert.True(IconExtractor.TryGetInboxApp(file, file, WinDir, out var app));
        Assert.Equal(expected, app.EnglishName);
    }

    [Fact]
    public void TheWindowsCopyCountsWhateverTheLetterCase()
    {
        const string path = @"c:\windows\System32\NOTEPAD.EXE";
        Assert.True(IconExtractor.TryGetInboxApp(path, path, WinDir, out var app));
        Assert.Equal("Notepad", app.EnglishName);
    }

    [Fact]
    public void ASameNamedFileElsewhereIsNotTheInboxApp()
    {
        const string path = @"D:\Tools\notepad.exe";
        Assert.False(IconExtractor.TryGetInboxApp(path, path, WinDir, out _));
    }

    [Fact]
    public void AFolderThatOnlyStartsLikeTheWindowsFolderDoesNotCount()
    {
        const string path = @"C:\WindowsOld\notepad.exe";
        Assert.False(IconExtractor.TryGetInboxApp(path, path, WinDir, out _));
    }

    [Fact]
    public void OtherProgramsAreNotInboxApps()
    {
        Assert.False(IconExtractor.TryGetInboxApp("cmd.exe", @"C:\Windows\System32\cmd.exe", WinDir, out _));
    }

    [Fact]
    public void EnglishCountsAsChosenOnlyWhenPickedInPreferences()
    {
        Strings.SetLanguage("en");
        Assert.True(Strings.EnglishChosen);

        Strings.SetLanguage("ko");
        Assert.False(Strings.EnglishChosen);

        Strings.SetLanguage("system");
        Assert.False(Strings.EnglishChosen);
    }

    [Fact]
    public void WithEnglishChosenTheEnglishNameIsShown()
    {
        Strings.SetLanguage("en");
        IconExtractor.ClearDisplayNames();

        Assert.Equal("Notepad", IconExtractor.GetDisplayName("notepad.exe"));
        Assert.Equal("File Explorer", IconExtractor.GetDisplayName("explorer.exe"));
        Assert.Equal("Calculator", IconExtractor.GetDisplayName("calc.exe"));
    }

    /// <summary>A name looked up in another language is not kept once the names are cleared.</summary>
    [Fact]
    public void ClearingTheNamesLetsTheLanguageChangeShow()
    {
        Strings.SetLanguage("system");
        IconExtractor.ClearDisplayNames();
        var before = IconExtractor.GetDisplayName("notepad.exe");
        Assert.Equal(before, IconExtractor.GetCachedDisplayName("notepad.exe"));

        Strings.SetLanguage("en");
        IconExtractor.ClearDisplayNames();
        Assert.Null(IconExtractor.GetCachedDisplayName("notepad.exe"));
        Assert.Equal("Notepad", IconExtractor.GetDisplayName("notepad.exe"));
    }
}
