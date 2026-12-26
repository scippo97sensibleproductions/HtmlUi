#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses top-level comma lists so each longhand shares one splitting loop.</summary>
internal static class CommaList
{
    /// <summary>One comma-list item parser: consumes a trimmed part or fails.</summary>
    public delegate bool TryParser<T>(string part, [MaybeNullWhen(false)] out T item);

    /// <summary>Maps each top-level part through a parser, returning false on the first failure.</summary>
    public static bool TryParse<T>(string text, TryParser<T> parser, out ImmutableArray<T> items)
    {
        items = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!TopLevelSplit.TrySplit(text.Trim(), ',', out string[] parts)) return false;
        var list = new List<T>(parts.Length);
        for (int i = 0; i < parts.Length; i++)
        {
            if (!parser(parts[i], out T? item)) return false;
            list.Add(item);
        }
        items = [.. list];
        return true;
    }
}
