#nullable enable
namespace HtmlUi.Css;

/// <summary>One named @keyframes block referenced by AnimationSpec.</summary>
public sealed record KeyframesRule
{
    /// <summary>Name animations refer to.</summary>
    public string Name { get; init; } = "";

    /// <summary>Stops sorted by offset.</summary>
    public Keyframe[] Frames { get; init; } = [];
}
