#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>One keyframe stop at a fraction of the animation duration.</summary>
public sealed record Keyframe
{
    /// <summary>Position within the animation, 0 at the start and 1 at the end.</summary>
    public float Offset { get; init; }
    /// <summary>Declarations set at this stop.</summary>
    public IReadOnlyList<Declaration> Declarations { get; init; } = [];
}
