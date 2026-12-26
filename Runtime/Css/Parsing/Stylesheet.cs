#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>A parsed stylesheet: rules in source order plus named keyframes and font faces.</summary>
public sealed record Stylesheet
{
    /// <summary>Style rules in source order (@media already folded into each rule).</summary>
    public IReadOnlyList<StyleRule> Rules { get; init; } = [];

    /// <summary>@keyframes by name; a later rule with the same name replaces an earlier one.</summary>
    public IReadOnlyDictionary<string, KeyframesRule> Keyframes { get; init; } = new Dictionary<string, KeyframesRule>();

    /// <summary>@font-face rules in source order.</summary>
    public IReadOnlyList<FontFaceRule> FontFaces { get; init; } = [];
}
