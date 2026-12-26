#nullable enable
using System;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Which transition of an element applies to a property.</summary>
internal static class TransitionRules
{
    /// <summary>The last entry that names the property, a shorthand of it or all; null when it changes at once.</summary>
    public static TransitionSpec? Find(ImmutableArray<TransitionSpec> specs, LonghandHandler property)
    {
        if (!property.IsAnimatable) return null;
        for (int i = specs.Length - 1; i >= 0; i--)
            if (Covers(specs[i].Property, property)) return specs[i];
        return null;
    }

    /// <summary>True when a transition entry names the property, <c>all</c>, or a shorthand containing it.</summary>
    private static bool Covers(string name, LonghandHandler property)
        => name == "all" || name == property.Name
            || PropertyTable.TryGet(name, out var handler) && handler is ShorthandHandler shorthand && Array.IndexOf(shorthand.Longhands, property) >= 0;
}
