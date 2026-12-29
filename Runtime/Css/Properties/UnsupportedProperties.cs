#nullable enable
using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Well-known properties the engine does not have, with what to do instead.</summary>
internal static class UnsupportedProperties
{
    /// <summary>They only tune how a browser works or feels, so leaving them out changes nothing on the screen.</summary>
    private static readonly FrozenSet<string> Harmless = FrozenSet.Create(StringComparer.OrdinalIgnoreCase,
        "will-change", "user-select", "appearance", "contain", "touch-action", "scroll-behavior", "text-rendering",
        "font-smoothing", "osx-font-smoothing", "tap-highlight-color", "text-size-adjust", "overflow-scrolling", "touch-callout");

    private static readonly FrozenDictionary<string, string> Alternatives = new Dictionary<string, string>
    {
        ["float"] = "use display: flex",
        ["clear"] = "use display: flex",
        ["columns"] = "use display: flex",
        ["grid"] = "use grid-template-columns and grid-template-rows",
        ["grid-template"] = "use grid-template-columns and grid-template-rows",
        ["grid-template-areas"] = "place the children with grid-column and grid-row",
        ["grid-area"] = "use grid-column and grid-row",
        ["grid-gap"] = "use gap",
        ["grid-row-gap"] = "use row-gap",
        ["grid-column-gap"] = "use column-gap",
        ["filter"] = "use box-shadow, opacity or an image",
        ["backdrop-filter"] = "use box-shadow, opacity or an image",
        ["mix-blend-mode"] = "use opacity, or an image that is already blended",
        ["background-blend-mode"] = "use opacity, or an image that is already blended",
        ["background-clip"] = "use a second element for the part that differs",
        ["background-attachment"] = "put the background on an element with position: fixed",
        ["box-decoration-break"] = "give each line its own element",
        ["tab-size"] = "a tab always goes to the next multiple of 8 characters",
        ["text-stroke"] = "use text-shadow with several offsets",
        ["text-fill-color"] = "use color",
        ["line-clamp"] = "use white-space: nowrap with text-overflow: ellipsis, or max-height with overflow: hidden",
        ["box-orient"] = "use display: flex with flex-direction",
        ["font-variant"] = "use text-transform: uppercase with a smaller font-size",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly string[] VendorPrefixes = ["-webkit-", "-moz-", "-ms-", "-o-"];

    /// <summary>True for a property that can be left out without anyone noticing.</summary>
    public static bool IsHarmless(string name) => Harmless.Contains(WithoutPrefix(name));

    /// <summary>What to do instead of a known property; null for a name that is not known.</summary>
    public static string? AlternativeTo(string name)
    {
        string standard = WithoutPrefix(name);
        if (Alternatives.TryGetValue(standard, out string? alternative)) return alternative;
        if (standard.Length == name.Length) return null;
        return PropertyTable.TryGet(standard, out _) ? $"write {standard} without the prefix" : "properties with a browser prefix are not supported";
    }

    /// <summary>Strips one vendor prefix (-webkit- etc.) when present.</summary>
    private static string WithoutPrefix(string name)
    {
        foreach (string prefix in VendorPrefixes)
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return name[prefix.Length..];
        return name;
    }
}
