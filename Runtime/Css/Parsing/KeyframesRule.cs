#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>One named @keyframes block referenced by AnimationSpec.</summary>
public sealed record KeyframesRule
{
    /// <summary>Name animations refer to.</summary>
    public string Name { get; init; } = "";

    /// <summary>Stops sorted by offset.</summary>
    public IReadOnlyList<Keyframe> Frames { get; init; } = [];
}
