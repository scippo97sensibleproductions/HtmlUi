#nullable enable
using System.Globalization;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Finds where a line may end.</summary>
internal static class BreakOpportunities
{
    /// <summary>One entry per character: true when a line may end right before it. Entry 0 is always false.</summary>
    public static bool[] Find(InlineContent content)
    {
        string text = content.Text;
        bool[] breaks = new bool[text.Length];
        if (text.Length == 0) return breaks;
        bool[] wraps = CharWrapping(content);
        for (int i = 1; i < text.Length; i++) breaks[i] = MayBreak(text, i, wraps);
        return breaks;
    }

    /// <summary>Per character: may a line end next to it under its own box's white-space?</summary>
    private static bool[] CharWrapping(InlineContent content)
    {
        bool[] wraps = new bool[content.Text.Length];
        foreach (var item in content.Items)
        {
            bool wrapsHere = WrapsAt(item);
            if (item.Kind == InlineItemKind.Text)
            {
                for (int i = item.Start; i < item.End; i++) wraps[i] = wrapsHere;
            }
            else if (item.Kind == InlineItemKind.Atomic)
            {
                wraps[item.Start] = wrapsHere;
            }
        }
        return wraps;
    }

    /// <summary>True when the item's box lets a break fall next to its characters.</summary>
    private static bool WrapsAt(in InlineItem item)
    {
        var style = item.Kind == InlineItemKind.Text ? item.Box.Style : item.Owner.Style;
        return style.WhiteSpace is not (WhiteSpace.NoWrap or WhiteSpace.Pre);
    }

    /// <summary>True when a line may end between the characters at i-1 and i; the first matching rule decides.</summary>
    private static bool MayBreak(string text, int i, bool[] wraps)
    {
        char prev = text[i - 1];
        char next = text[i];
        if (char.IsLowSurrogate(next)) return false;
        if (Stays(prev, next)) return false;
        if (!wraps[i - 1] && !wraps[i]) return false;
        if (next == ' ') return false;
        if (prev == ' ') return true;
        if (IsNoBreak(prev) || IsNoBreak(next)) return false;
        if (prev == '\u200B') return true;
        if (prev == InlineContent.AtomicChar || next == InlineContent.AtomicChar) return true;
        if (HyphenBreak(text, i)) return true;
        return (EastAsianText.IsCjk(prev) || EastAsianText.IsCjk(next)) && !CjkBlock(prev, next);
    }

    /// <summary>True for joins that must hold: before a combining mark or a selector, and around the joiner.</summary>
    private static bool Stays(char prev, char next)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(next);
        bool mark = category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
        bool selector = next is >= '\uFE00' and <= '\uFE0F';
        return mark || selector || next == '\u200D' || prev == '\u200D';
    }

    /// <summary>True for spaces that pin their neighbours together: the non-breaking ones and the word joiner.</summary>
    private static bool IsNoBreak(char c) => c is '\u00A0' or '\u202F' or '\u2060';

    /// <summary>True after a hyphen between a word character and a letter, so numbers like 5 stay whole.</summary>
    private static bool HyphenBreak(string text, int i)
    {
        char prev = text[i - 1];
        if ((prev != '-' && prev != '\u2010') || i < 2) return false;
        char before = text[i - 2];
        return char.IsLetterOrDigit(before) && char.IsLetter(text[i]);
    }

    /// <summary>True where a break next to an East Asian character is forbidden: at its closing or opening marks.</summary>
    private static bool CjkBlock(char prev, char next) =>
        EastAsianText.Closing.Contains(next) || EastAsianText.Opening.Contains(prev);
}
