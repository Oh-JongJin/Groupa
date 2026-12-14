import Foundation

/// Matching for the popup's search: ignores case, accents and width, and understands Hangul while it is
/// still being typed ("계ㅅ" and "계사" both find "계산기", "갑" finds "가방").
enum SearchText {
    /// True when `needle` occurs in `text` (`anchored`: at its start).
    static func matches(_ text: String, _ needle: String, anchored: Bool = false) -> Bool {
        let haystack = key(text)
        for candidate in needleKeys(needle) where !candidate.isEmpty {
            if anchored ? haystack.starts(with: candidate) : contains(haystack, candidate) { return true }
        }
        return false
    }

    /// Folded and split into Hangul letters (jamo), so a half-typed syllable is a prefix of the whole one.
    static func key(_ text: String) -> [Unicode.Scalar] {
        let folded = text.folding(options: [.caseInsensitive, .diacriticInsensitive, .widthInsensitive], locale: nil)
        var scalars: [Unicode.Scalar] = []
        for scalar in folded.decomposedStringWithCanonicalMapping.unicodeScalars {
            scalars.append(conjoining(scalar))
        }
        return scalars
    }

    /// The key itself, plus the reading where its last final consonant starts the next syllable:
    /// an input method shows "가" + "ㅂ" as "갑" until the next vowel arrives.
    private static func needleKeys(_ needle: String) -> [[Unicode.Scalar]] {
        let base = key(needle)
        guard let last = base.last, let moved = finalAsInitials[last.value] else { return [base] }
        return [base, base.dropLast() + moved.compactMap(Unicode.Scalar.init)]
    }

    private static func contains(_ haystack: [Unicode.Scalar], _ needle: [Unicode.Scalar]) -> Bool {
        guard needle.count <= haystack.count else { return false }
        for start in 0...(haystack.count - needle.count) where haystack[start] == needle[0] {
            if haystack[start..<(start + needle.count)].elementsEqual(needle) { return true }
        }
        return false
    }

    /// A consonant or vowel typed on its own ("ㄱ", "ㅏ") arrives as a compatibility letter; syllables
    /// decompose into conjoining ones. Map the former onto the latter (consonants as initials).
    private static func conjoining(_ scalar: Unicode.Scalar) -> Unicode.Scalar {
        if let index = compatibilityConsonants.firstIndex(of: scalar) {
            return Unicode.Scalar(UInt32(0x1100 + index))!
        }
        if (0x314F...0x3163).contains(scalar.value) {
            return Unicode.Scalar(scalar.value - 0x314F + 0x1161)!
        }
        return scalar
    }

    /// ㄱ ㄲ ㄴ ㄷ ㄸ ㄹ ㅁ ㅂ ㅃ ㅅ ㅆ ㅇ ㅈ ㅉ ㅊ ㅋ ㅌ ㅍ ㅎ, in the order of the initial consonants U+1100…
    private static let compatibilityConsonants = Array("ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ".unicodeScalars)

    /// Final consonant -> what it becomes when it moves to the next syllable (a double final leaves
    /// its first half behind as a final).
    private static let finalAsInitials: [UInt32: [UInt32]] = [
        0x11A8: [0x1100], 0x11A9: [0x1101], 0x11AB: [0x1102], 0x11AE: [0x1103], 0x11AF: [0x1105],
        0x11B7: [0x1106], 0x11B8: [0x1107], 0x11BA: [0x1109], 0x11BB: [0x110A], 0x11BC: [0x110B],
        0x11BD: [0x110C], 0x11BE: [0x110E], 0x11BF: [0x110F], 0x11C0: [0x1110], 0x11C1: [0x1111],
        0x11C2: [0x1112],
        0x11AA: [0x11A8, 0x1109], 0x11AC: [0x11AB, 0x110C], 0x11AD: [0x11AB, 0x1112],
        0x11B0: [0x11AF, 0x1100], 0x11B1: [0x11AF, 0x1106], 0x11B2: [0x11AF, 0x1107],
        0x11B3: [0x11AF, 0x1109], 0x11B4: [0x11AF, 0x1110], 0x11B5: [0x11AF, 0x1111],
        0x11B6: [0x11AF, 0x1112], 0x11B9: [0x11B8, 0x1109],
    ]
}
