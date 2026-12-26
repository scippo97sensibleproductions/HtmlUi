#nullable enable
using System.Collections.Frozen;

namespace HtmlUi.Layout;

/// <summary>Which characters take part in East Asian line breaking, where a break may fall between almost any two of them.</summary>
internal static class EastAsianText
{
    /// <summary>Characters after which a break may not fall: closing punctuation, small kana and the prolonged sound mark.</summary>
    internal static readonly FrozenSet<char> Closing = FrozenSet.ToFrozenSet(
        [')', ']', '}', ',', '.', '!', '?', ':', ';',
         '\u3001', '\u3002', '\u3009', '\u300B', '\u300D', '\u300F', '\u3011', '\u3015',
         '\uFF01', '\uFF09', '\uFF0C', '\uFF0E', '\uFF1A', '\uFF1B', '\uFF1F', '\uFF3D', '\uFF5D',
         '\u30FC', '\u3041', '\u3043', '\u3045', '\u3047', '\u3049', '\u3063', '\u3083', '\u3085', '\u3087',
         '\u30A1', '\u30A3', '\u30A5', '\u30A7', '\u30A9', '\u30C3', '\u30E3', '\u30E5', '\u30E7']);

    /// <summary>Characters before which a break may not fall: opening punctuation starts a word, it never ends one.</summary>
    internal static readonly FrozenSet<char> Opening = FrozenSet.ToFrozenSet(
        ['(', '[', '{',
         '\u3008', '\u300A', '\u300C', '\u300E', '\u3010', '\u3014',
         '\uFF08', '\uFF3B', '\uFF5B']);

    /// <summary>True for the blocks where breaks fall freely between neighbours.</summary>
    internal static bool IsCjk(char c) =>
        c is (>= '\u3040' and <= '\u30FF') or (>= '\u3400' and <= '\u4DBF') or (>= '\u4E00' and <= '\u9FFF')
            or (>= '\uAC00' and <= '\uD7AF') or (>= '\uF900' and <= '\uFAFF') or (>= '\uFF66' and <= '\uFF9D')
            or (>= '\u3000' and <= '\u303F') or (>= '\uFF01' and <= '\uFF5E');
}
