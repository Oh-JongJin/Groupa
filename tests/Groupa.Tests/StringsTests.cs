using JumpListLauncher.Helpers;

namespace Groupa.Tests;

[Collection(SharedStateCollection.Name)]
public class StringsTests : IDisposable
{
    public void Dispose()
    {
        Strings.SetLanguage("system");
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void KoreanAndEnglishHaveTheSameTexts()
    {
        var onlyKorean = Strings.Ko.Keys.Except(Strings.En.Keys).Order().ToArray();
        var onlyEnglish = Strings.En.Keys.Except(Strings.Ko.Keys).Order().ToArray();

        Assert.True(onlyKorean.Length == 0, "No English text for: " + string.Join(", ", onlyKorean));
        Assert.True(onlyEnglish.Length == 0, "No Korean text for: " + string.Join(", ", onlyEnglish));
    }

    [Fact]
    public void NoTextIsEmpty()
    {
        var empty = Strings.Ko.Concat(Strings.En).Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key);
        Assert.Empty(empty);
    }

    /// <summary>A text with {0} is filled in by the same code in both languages.</summary>
    [Fact]
    public void PlaceholdersMatchBetweenTheLanguages()
    {
        static string[] Placeholders(string text) =>
            System.Text.RegularExpressions.Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Distinct().Order().ToArray();

        foreach (var (key, korean) in Strings.Ko)
        {
            if (!Strings.En.TryGetValue(key, out var english)) continue;
            Assert.True(Placeholders(korean).SequenceEqual(Placeholders(english)), $"{key}: placeholders differ");
        }
    }

    [Fact]
    public void TheChosenLanguageIsUsed()
    {
        Strings.SetLanguage("ko");
        Assert.True(Strings.IsKorean);
        Assert.Equal(Strings.Ko["Cancel"], Strings.Get("Cancel"));

        Strings.SetLanguage("en");
        Assert.False(Strings.IsKorean);
        Assert.Equal("Cancel", Strings.Get("Cancel"));
    }

    [Fact]
    public void AnUnknownKeyIsShownAsItself()
    {
        Strings.SetLanguage("en");
        Assert.Equal("NoSuchText", Strings.Get("NoSuchText"));
    }
}
