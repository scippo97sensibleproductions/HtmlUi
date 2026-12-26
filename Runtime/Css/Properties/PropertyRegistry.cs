#nullable enable
using HtmlUi.Dom;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics.CodeAnalysis;

namespace HtmlUi.Css;

/// <summary>Descriptions of all supported CSS properties, for tools and documentation.</summary>
public static class PropertyRegistry
{
    /// <summary>Every supported property, described once; the css-reference is generated from this.</summary>
    public static IReadOnlyList<PropertyDefinition> All { get; } = PropertyTable.All.Select(p => p.Describe()).ToArray();

    /// <summary>Looks up a property by name, case-insensitively.</summary>
    public static bool TryGet(string name, [NotNullWhen(true)] out PropertyDefinition? definition)
    {
        bool found = PropertyTable.TryGet(name, out var handler);
        definition = handler?.Describe();
        return found;
    }

    /// <summary>The supported property a misspelt name most likely means, or null.</summary>
    public static string? Suggest(string unknownName)
    {
        if (string.IsNullOrEmpty(unknownName)) return null;
        string[] names = PropertyTable.All.Select(p => p.Name).ToArray();
        return NameSuggestion.Best(unknownName, names);
    }
}
