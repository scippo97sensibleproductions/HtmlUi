#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Splits a value only at nesting depth zero because commas inside functions or strings are data, not separators.</summary>
internal static class TopLevelSplit
{
    /// <summary>Returns the top-level pieces, trimmed, or false when brackets or quotes are unbalanced.</summary>
    public static bool TrySplit(string text, char separator, out string[] parts)
    {
        parts = [];
        if (text is null) return false;
        var list = new List<string>();
        int start = 0;
        var reader = new StyleTextReader(text);
        while (reader.MoveNext())
        {
            if (reader.Depth != 0 || reader.Current != separator || reader.IsComment) continue;
            list.Add(text.AsSpan(start, reader.Index - start).Trim().ToString());
            start = reader.End;
        }
        if (!reader.IsBalanced) return false;
        list.Add(text.AsSpan(start).Trim().ToString());
        parts = [.. list];
        return true;
    }

    /// <summary>Splits on the given separator, returning an empty array on bad input so callers never throw.</summary>
    public static string[] Split(string text, char separator) => TrySplit(text, separator, out string[] parts) ? parts : [];

    /// <summary>Tokenises with "/" as its own token only at depth zero, so calc and url stay whole.</summary>
    public static bool TryTokensWithSlash(string text, out string[] tokens)
    {
        tokens = [];
        if (!TrySplit(text, '/', out string[] slashParts)) return false;
        var list = new List<string>();
        for (int s = 0; s < slashParts.Length; s++)
        {
            list.AddRange(Tokens(slashParts[s]));
            if (s < slashParts.Length - 1) list.Add("/");
        }
        tokens = [.. list];
        return true;
    }

    /// <summary>Returns the whitespace-delimited tokens at depth zero, keeping function calls intact.</summary>
    public static string[] Tokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var list = new List<string>();
        int start = -1;
        var reader = new StyleTextReader(text);
        while (reader.MoveNext())
        {
            bool isSpace = reader.Depth == 0 && char.IsWhiteSpace(reader.Current);
            if (!isSpace && start < 0) start = reader.Index;
            if (!isSpace || start < 0) continue;
            list.Add(text[start..reader.Index]);
            start = -1;
        }
        if (start >= 0) list.Add(text[start..]);
        return [.. list];
    }
}
