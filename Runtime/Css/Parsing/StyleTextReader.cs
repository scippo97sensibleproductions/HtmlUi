#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>
/// Steps through CSS text one item at a time: a character, a whole string, a whole comment or an escaped character.
/// The only place that knows where strings and comments end and how brackets nest; everything that splits or searches
/// CSS text is written with it.
/// </summary>
internal ref struct StyleTextReader(ReadOnlySpan<char> text, int start = 0)
{
    private readonly ReadOnlySpan<char> text = text;
    private int parens, squares, braces;
    private bool isBroken;

    /// <summary>Where the current item starts.</summary>
    public int Index { get; private set; } = start;

    /// <summary>The place after the current item.</summary>
    public int End { get; private set; } = start;

    /// <summary>How many brackets are open around the current item. An outermost bracket itself has depth 0.</summary>
    public int Depth { get; private set; }

    /// <summary>The first character of the item: a quote for a string, a backslash for an escaped character.</summary>
    public readonly char Current => text[Index];

    /// <summary>True on a comment.</summary>
    public readonly bool IsComment => Current == '/' && End - Index > 1;

    /// <summary>After the last item: true when every string and bracket was closed and none was closed twice.</summary>
    public readonly bool IsBalanced => !isBroken && parens + squares + braces == 0;

    /// <summary>Goes to the next item; false at the end of the text.</summary>
    public bool MoveNext()
    {
        Index = End;
        if (Index >= text.Length) return false;
        char c = text[Index];
        End = Index + 1;
        Depth = parens + squares + braces;
        switch (c)
        {
            case '\\': End = AfterEscape(text, Index); break;
            case '"' or '\'':
                End = AfterString(text, Index, out bool isClosed);
                isBroken |= !isClosed;
                break;
            case '/' when IsCommentStart(text, Index): End = AfterComment(text, Index); break;
            case '(': parens++; break;
            case '[': squares++; break;
            case '{': braces++; break;
            case ')': Close(ref parens); break;
            case ']': Close(ref squares); break;
            case '}': Close(ref braces); break;
        }
        return true;
    }

    /// <summary>True when a comment starts at the index.</summary>
    public static bool IsCommentStart(ReadOnlySpan<char> text, int index)
        => index + 1 < text.Length && text[index] == '/' && text[index + 1] == '*';

    /// <summary>The place after the comment that starts at the index; the end of the text when it is never closed.</summary>
    public static int AfterComment(ReadOnlySpan<char> text, int start)
    {
        int from = Math.Min(start + 2, text.Length);
        int length = text[from..].IndexOf("*/", StringComparison.Ordinal);
        return length < 0 ? text.Length : from + length + 2;
    }

    /// <summary>The place after the string that starts at the index. A string that is not closed ends before its line break.</summary>
    public static int AfterString(ReadOnlySpan<char> text, int start, out bool isClosed)
    {
        isClosed = false;
        int i = start + 1;
        while (i < text.Length)
        {
            char c = text[i];
            if (c is '\n' or '\r' or '\f') return i;
            if (c == '\\') { i = AfterEscape(text, i); continue; }
            i++;
            if (c != text[start]) continue;
            isClosed = true;
            return i;
        }
        return text.Length;
    }

    /// <summary>The place after an escape: the escaped character, where a CRLF counts as one line break.</summary>
    private static int AfterEscape(ReadOnlySpan<char> text, int start)
    {
        bool isWindowsBreak = start + 2 < text.Length && text[start + 1] == '\r' && text[start + 2] == '\n';
        return Math.Min(start + (isWindowsBreak ? 3 : 2), text.Length);
    }

    /// <summary>Closes one bracket kind; closing without an opener marks the text unbalanced.</summary>
    private void Close(ref int open)
    {
        if (open == 0) { isBroken = true; return; }
        open--;
        Depth--;
    }
}
