#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Forward cursor over a value span so calc parsing reads tokens in order without re-slicing.</summary>
internal ref struct SpanCursor(ReadOnlySpan<char> text)
{
    private readonly ReadOnlySpan<char> text = text;

    /// <summary>Current read position.</summary>
    public int Pos { get; set; }

    /// <summary>Whether the cursor has passed the last character.</summary>
    public bool AtEnd => Pos >= text.Length;

    /// <summary>The unread remainder.</summary>
    public ReadOnlySpan<char> Remaining => text.Slice(Pos);

    /// <summary>Returns the character at the cursor, or a null sentinel at the end.</summary>
    public char Peek() => Pos < text.Length ? text[Pos] : '\0';

    /// <summary>Returns the character at an absolute index, or a null sentinel outside the span.</summary>
    public char PeekAt(int index) => index >= 0 && index < text.Length ? text[index] : '\0';

    /// <summary>Advances past the given number of characters.</summary>
    public void Advance(int count = 1) => Pos += count;

    /// <summary>Skips whitespace at the cursor.</summary>
    public void SkipWhitespace()
    {
        while (Pos < text.Length && char.IsWhiteSpace(text[Pos])) Pos++;
    }
}
