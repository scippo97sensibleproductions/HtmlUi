#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Frozen;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>All property handlers. A new property is one entry in one of the groups listed here.</summary>
internal static class PropertyTable
{
    /// <summary>Every handler (longhands and shorthands) of every property group.</summary>
    public static PropertyHandler[] All { get; } =
    [
        .. TextProperties.All, .. BoxProperties.All, .. SpacingProperties.All, .. FlexProperties.All, .. GridProperties.All, .. BorderProperties.All,
        .. BackgroundProperties.All, .. TransformProperties.All, .. AnimationProperties.All,
    ];

    /// <summary>The longhands by their Index.</summary>
    public static LonghandHandler[] Longhands { get; } = Number(All.OfType<LonghandHandler>().ToArray());

    /// <summary>Handler lookup by name (case-insensitive).</summary>
    private static readonly FrozenDictionary<string, PropertyHandler> ByName = All.ToFrozenDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Looks up a handler by property name, case-insensitively.</summary>
    public static bool TryGet(string name, [NotNullWhen(true)] out PropertyHandler? handler) => ByName.TryGetValue(name, out handler);

    /// <summary>Stamps each longhand with its index, which is how cascaded winners are addressed.</summary>
    private static LonghandHandler[] Number(LonghandHandler[] longhands)
    {
        for (int i = 0; i < longhands.Length; i++) longhands[i].Index = i;
        return longhands;
    }
}
