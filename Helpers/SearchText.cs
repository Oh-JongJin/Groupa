using System.Globalization;
using System.Text;

namespace JumpListLauncher.Helpers;

/// <summary>
/// Matching for the popup's search: ignores case, accents and width, and understands Hangul while it is
/// still being typed ("계ㅅ" and "계사" both find "계산기", "갑" finds "가방").
/// Same rules as the macOS app (macos/Sources/Groupa/SearchText.swift).
/// </summary>
internal static class SearchText
{
    /// <summary>True when <paramref name="needle"/> occurs in <paramref name="text"/> (<paramref name="anchored"/>: at its start).</summary>
    public static bool Matches(string text, string needle, bool anchored = false)
    {
        var haystack = Key(text);
        foreach (var candidate in NeedleKeys(needle))
        {
            if (candidate.Length == 0) continue;
            if (anchored ? haystack.StartsWith(candidate, StringComparison.Ordinal)
                         : haystack.Contains(candidate, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Folded and split into Hangul letters (jamo), so a half-typed syllable is a prefix of the whole one.
    /// Compatibility decomposition does most of it: full-width letters become plain ones, accents come off
    /// as separate marks (dropped here), a syllable becomes its letters, and a consonant or vowel typed on
    /// its own ("ㄱ", "ㅏ") becomes the letter a syllable is made of (consonants as initials).
    /// </summary>
    internal static string Key(string text)
    {
        string decomposed;
        try { decomposed = text.Normalize(NormalizationForm.FormKD); }
        catch (ArgumentException) { decomposed = text; } // not valid Unicode (a lone surrogate in a file name)

        var key = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark)
                continue;
            key.Append(char.ToLowerInvariant(c));
        }
        return key.ToString();
    }

    /// <summary>
    /// The key itself, plus the reading where its last final consonant starts the next syllable:
    /// an input method shows "가" + "ㅂ" as "갑" until the next vowel arrives.
    /// </summary>
    private static IEnumerable<string> NeedleKeys(string needle)
    {
        var key = Key(needle);
        yield return key;
        if (key.Length > 0 && FinalAsInitials.TryGetValue(key[^1], out var moved))
            yield return key[..^1] + moved;
    }

    /// <summary>
    /// Final consonant → what it becomes when it moves to the next syllable (a double final leaves its
    /// first half behind as a final).
    /// </summary>
    private static readonly Dictionary<char, string> FinalAsInitials = new()
    {
        ['ᆨ'] = "ᄀ", ['ᆩ'] = "ᄁ", ['ᆫ'] = "ᄂ", ['ᆮ'] = "ᄃ",
        ['ᆯ'] = "ᄅ", ['ᆷ'] = "ᄆ", ['ᆸ'] = "ᄇ", ['ᆺ'] = "ᄉ",
        ['ᆻ'] = "ᄊ", ['ᆼ'] = "ᄋ", ['ᆽ'] = "ᄌ", ['ᆾ'] = "ᄎ",
        ['ᆿ'] = "ᄏ", ['ᇀ'] = "ᄐ", ['ᇁ'] = "ᄑ", ['ᇂ'] = "ᄒ",
        ['ᆪ'] = "ᆨᄉ", ['ᆬ'] = "ᆫᄌ", ['ᆭ'] = "ᆫᄒ",
        ['ᆰ'] = "ᆯᄀ", ['ᆱ'] = "ᆯᄆ", ['ᆲ'] = "ᆯᄇ",
        ['ᆳ'] = "ᆯᄉ", ['ᆴ'] = "ᆯᄐ", ['ᆵ'] = "ᆯᄑ",
        ['ᆶ'] = "ᆯᄒ", ['ᆹ'] = "ᆸᄉ",
    };
}
