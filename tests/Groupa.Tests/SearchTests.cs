using JumpListLauncher.Helpers;

namespace Groupa.Tests;

/// <summary>The same cases as the macOS app (macos/Tests/GroupaTests/SearchTests.swift).</summary>
public class SearchTextTests
{
    [Fact]
    public void IgnoresCaseAccentsAndWidth()
    {
        Assert.True(SearchText.Matches("Calculator", "calc"));
        Assert.True(SearchText.Matches("calculator", "CALC"));
        Assert.True(SearchText.Matches("Café", "cafe"));
        Assert.True(SearchText.Matches("Cafe", "café"));
        Assert.True(SearchText.Matches("Ｃａｌｃ", "calc")); // full-width letters
        Assert.False(SearchText.Matches("Calculator", "calx"));
        Assert.False(SearchText.Matches("Calculator", ""));
    }

    [Fact]
    public void AnchoredMatchesOnlyTheStart()
    {
        Assert.True(SearchText.Matches("Visual Studio Code", "vis", anchored: true));
        Assert.False(SearchText.Matches("Visual Studio Code", "code", anchored: true));
        Assert.True(SearchText.Matches("Visual Studio Code", "code"));
    }

    [Fact]
    public void WholeHangulSyllables()
    {
        Assert.True(SearchText.Matches("계산기", "계산"));
        Assert.True(SearchText.Matches("계산기", "산기"));
        Assert.False(SearchText.Matches("계산기", "메모"));
    }

    /// <summary>Each step of typing 계산기 on a two-set keyboard: ㄱ, 계, 곗 (계+ㅅ), 계사, 계산…</summary>
    [Theory]
    [InlineData("ㄱ")]
    [InlineData("계")]
    [InlineData("곗")]
    [InlineData("계ㅅ")]
    [InlineData("계사")]
    [InlineData("계산")]
    [InlineData("계산ㄱ")]
    [InlineData("계산기")]
    public void HangulWhileItIsBeingTyped(string typed)
    {
        Assert.True(SearchText.Matches("계산기", typed, anchored: true));
    }

    [Fact]
    public void HangulThatIsSomethingElse()
    {
        Assert.False(SearchText.Matches("계산기", "ㄴ", anchored: true));
        Assert.False(SearchText.Matches("계산기", "계소"));
        Assert.False(SearchText.Matches("계산기", "개"));
    }

    [Fact]
    public void AFinalConsonantMayStartTheNextSyllable()
    {
        Assert.True(SearchText.Matches("가방", "갑")); // 가 + ㅂ shows as 갑 until the vowel is typed
        Assert.True(SearchText.Matches("달력", "달ㄹ"));
        Assert.True(SearchText.Matches("갑상선", "값")); // a double final leaves its first half behind
        Assert.False(SearchText.Matches("가방", "간"));
    }

    [Fact]
    public void ALoneVowelMatchesInsideASyllable()
    {
        Assert.True(SearchText.Matches("메모", "ㅁㅔ"));
        Assert.False(SearchText.Matches("메모", "ㅏ"));
    }

    [Fact]
    public void MixedTextAndOddInput()
    {
        Assert.True(SearchText.Matches("한글 2024", "글 20"));
        Assert.True(SearchText.Matches("7-Zip File Manager", "7-z", anchored: true));
        Assert.False(SearchText.Matches("", "a"));
        Assert.False(SearchText.Matches("abc", "\ud800")); // a lone surrogate is not an error
    }
}

public class PopupSearchTests
{
    private sealed record App(string Name, string Path);

    private static readonly App Notepad = new("메모장", @"C:\Windows\System32\notepad.exe");
    private static readonly App Calculator = new("계산기", "calc.exe");
    private static readonly App Calendar = new("Calendar", @"C:\Apps\Calendar\cal.exe");
    private static readonly App Code = new("Visual Studio Code", @"C:\Program Files\Microsoft VS Code\Code.exe");
    private static readonly App Site = new("깃허브", "https://www.github.com/Oh-JongJin/Groupa");

    private static string[] Find(App[][] groups, int current, string query) =>
        PopupSearch.Find(groups, current, query, a => a.Name, a => a.Path).Select(a => a.Name).ToArray();

    [Theory]
    [InlineData("a", true)]
    [InlineData(" 계 ", true)]
    [InlineData("", false)]
    [InlineData("   ", false)] // spaces alone are not a search
    [InlineData(null, false)]
    public void SpacesAloneAreNotASearch(string? query, bool searching)
    {
        Assert.Equal(searching, PopupSearch.IsSearching(query));
    }

    [Fact]
    public void LooksInEveryGroupCurrentOneFirst()
    {
        var groups = new[]
        {
            new[] { new App("Cat", "a.exe") },
            new[] { new App("Car", "b.exe") },
            new[] { new App("Cab", "c.exe") },
        };

        Assert.Equal(new[] { "Car", "Cat", "Cab" }, Find(groups, 1, "ca"));
        Assert.Equal(new[] { "Cat", "Car", "Cab" }, Find(groups, 0, "ca"));
        Assert.Empty(Find(groups, 1, "dog"));
    }

    [Fact]
    public void NamesThatStartWithTheTextComeFirst()
    {
        var groups = new[]
        {
            new[] { new App("My Editor", "a.exe"), new App("Editor Two", "b.exe") },
            new[] { new App("Edit Plus", "c.exe") },
        };

        // Starting with it (this group, then the others) before merely containing it
        Assert.Equal(new[] { "Editor Two", "Edit Plus", "My Editor" }, Find(groups, 0, "edit"));
    }

    [Fact]
    public void FindsAnItemByWhatItsPathPointsAt()
    {
        var groups = new[] { new[] { Notepad, Calculator, Site, Code } };

        Assert.Equal(new[] { "메모장" }, Find(groups, 0, "notepad"));
        Assert.Equal(new[] { "계산기" }, Find(groups, 0, "calc"));
        Assert.Equal(new[] { "깃허브" }, Find(groups, 0, "oh-jongjin"));
        Assert.Equal(new[] { "깃허브" }, Find(groups, 0, "github.com"));
    }

    [Theory]
    [InlineData("c")]        // the drive
    [InlineData("windows")]  // a folder above the file
    [InlineData("program")]
    [InlineData("exe")]
    public void TheFoldersAboveAnItemDoNotMatch(string query)
    {
        var groups = new[] { new[] { Notepad, new App("그림판", @"C:\Program Files\Paint\mspaint.exe") } };
        Assert.Empty(Find(groups, 0, query));
    }

    [Theory]
    [InlineData("https")]
    [InlineData("www")]
    public void TheSchemeOfAWebAddressDoesNotMatch(string query)
    {
        Assert.Empty(Find(new[] { new[] { Site } }, 0, query));
    }

    [Fact]
    public void HangulIsFoundWhileItIsBeingTyped()
    {
        var groups = new[] { new[] { Notepad, Calendar }, new[] { Calculator } };

        Assert.Equal(new[] { "계산기" }, Find(groups, 0, "ㄱ"));
        Assert.Equal(new[] { "계산기" }, Find(groups, 0, "곗"));
        Assert.Equal(new[] { "메모장" }, Find(groups, 0, "멤"));
    }

    [Fact]
    public void TheTextIsTrimmedAndAnEmptyOneFindsNothing()
    {
        var groups = new[] { new[] { Notepad, Calendar } };

        Assert.Equal(new[] { "Calendar" }, Find(groups, 0, "  cal "));
        Assert.Empty(Find(groups, 0, "   "));
    }

    [Fact]
    public void AGroupIndexOutOfRangeStillSearchesEverything()
    {
        var groups = new[] { new[] { Notepad }, new[] { Calendar } };

        Assert.Equal(new[] { "Calendar" }, Find(groups, 5, "cal"));
        Assert.Empty(Find(Array.Empty<App[]>(), 0, "cal"));
    }

    [Theory]
    [InlineData(@"C:\Windows\System32\notepad.exe", "notepad")]
    [InlineData(@"C:\Users\me\Desktop\Tool.LNK", "Tool")]
    [InlineData("calc.exe", "calc")]
    [InlineData(@"D:\Projects\groupa\", "groupa")]
    [InlineData(@"D:\Docs\report.v2.pdf", "report.v2.pdf")] // a document keeps its extension
    [InlineData(@"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App")]
    [InlineData("https://www.github.com/Oh-JongJin/Groupa", "github.com/Oh-JongJin/Groupa")]
    [InlineData("http://localhost:3000/", "localhost:3000/")]
    [InlineData("ms-settings:display", "ms-settings:display")]
    [InlineData(@"C:\", "C:")]
    [InlineData("", "")]
    public void PathKeywords(string path, string expected)
    {
        Assert.Equal(expected, PopupSearch.PathKeywords(path));
    }
}
