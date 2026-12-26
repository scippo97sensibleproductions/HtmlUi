#nullable enable
using System.Collections.Frozen;
using System;
using System.Linq;
using System.Diagnostics.CodeAnalysis;

namespace HtmlUi.Css;

/// <summary>The keywords of one property and what they mean.</summary>
internal sealed class Keywords<T>
{
    private readonly FrozenDictionary<string, T> values;

    public Keywords(params (string Name, T Value)[] entries)
    {
        values = entries.ToDictionary(e => e.Name, e => e.Value).ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        Syntax = string.Join(" | ", entries.Select(e => e.Name));
    }

    /// <summary>The keywords in the notation of CSS specifications.</summary>
    public string Syntax { get; }

    public bool TryParse(string text, in ValueContext context, [MaybeNullWhen(false)] out T value) => values.TryGetValue(text.Trim(), out value);
}
