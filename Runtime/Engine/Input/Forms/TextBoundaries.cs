#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Engine;

/// <summary>Where characters as people see them, and words, begin and end. Positions are UTF-16 offsets.</summary>
internal static class TextBoundaries
{
    /// <summary>Start of the next text element (combining sequence) after the index.</summary>
    public static int Next(string text, int index)
    {
        foreach (int start in StringInfo.ParseCombiningCharacters(text))
            if (start > index) return start;
        return text.Length;
    }

    /// <summary>Start of the text element the index falls in, or at.</summary>
    public static int Previous(string text, int index)
    {
        int before = 0;
        foreach (int start in StringInfo.ParseCombiningCharacters(text))
        {
            if (start >= index) break;
            before = start;
        }
        return before;
    }

    /// <summary>Skips the word or the run of signs at a position and the spaces after it.</summary>
    public static int NextWord(string text, int index)
    {
        index = Math.Clamp(index, 0, text.Length);
        if (index < text.Length) index = EndOfRun(text, index);
        while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
        return index;
    }

    /// <summary>Skips the spaces before a position and the word or run of signs before them.</summary>
    public static int PreviousWord(string text, int index)
    {
        index = Math.Clamp(index, 0, text.Length);
        while (index > 0 && char.IsWhiteSpace(text[index - 1])) index--;
        return index > 0 ? StartOfRun(text, index - 1) : 0;
    }

    /// <summary>First position of the run of equal kind around a character.</summary>
    public static int StartOfRun(string text, int index)
    {
        int kind = KindOf(text[index]);
        while (index > 0 && KindOf(text[index - 1]) == kind) index--;
        return index;
    }

    /// <summary>Position after the run of equal kind around a character.</summary>
    public static int EndOfRun(string text, int index)
    {
        int kind = KindOf(text[index]);
        while (index < text.Length && KindOf(text[index]) == kind) index++;
        return index;
    }

    /// <summary>Marks and surrogates count as part of a word, so no run ends inside a character.</summary>
    private static int KindOf(char c)
    {
        if (char.IsWhiteSpace(c)) return 0;
        return char.IsLetterOrDigit(c) || c == '_' || char.IsSurrogate(c) || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format ? 1 : 2;
    }
}
