#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>One url(...) in a CSS value. The only place that knows how an address is written there.</summary>
internal readonly record struct UrlFunction(int Start, int End, string Address)
{
    private const string Name = "url(";

    /// <summary>True when the text has a url(...) at the index.</summary>
    public static bool IsAt(ReadOnlySpan<char> text, int index)
        => text[index..].StartsWith(Name, StringComparison.OrdinalIgnoreCase) && (index == 0 || !ValueTokenizer.IsIdentChar(text[index - 1]));

    /// <summary>The next url(...) outside strings and comments, or null.</summary>
    public static UrlFunction? Find(string text, int from)
    {
        var reader = new StyleTextReader(text, from);
        while (reader.MoveNext())
            if (reader.Current is 'u' or 'U' && IsAt(text, reader.Index) && ReadAt(text, reader.Index) is { } found) return found;
        return null;
    }

    /// <summary>Reads the url(...) at the index; null when it is malformed. An address with spaces, quotes or brackets needs quotes.</summary>
    public static UrlFunction? ReadAt(string text, int index)
    {
        if (!IsAt(text, index)) return null;
        int start = SkipSpace(text, index + Name.Length), end = start, close;
        string address;
        if (start < text.Length && text[start] is '"' or '\'')
        {
            end = StyleTextReader.AfterString(text, start, out bool isClosed);
            if (!isClosed) return null;
            address = text[(start + 1)..(end - 1)];
        }
        else
        {
            while (end < text.Length && text[end] is not (')' or '(' or '"' or '\'') && !char.IsWhiteSpace(text[end])) end += text[end] == '\\' && end + 1 < text.Length ? 2 : 1;
            address = text[start..end];
        }
        close = SkipSpace(text, end);
        return close < text.Length && text[close] == ')' ? new UrlFunction(index, close + 1, CssScanner.DecodeEscapes(address)) : null;
    }

    /// <summary>Writes an address so that any character in it is safe.</summary>
    public static string Write(string address) => $"url(\"{address.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\")";

    /// <summary>Skips whitespace; url( allows spaces around the address.</summary>
    private static int SkipSpace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
        return index;
    }
}
