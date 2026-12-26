#nullable enable
namespace HtmlUi.Css;

/// <summary>linear-gradient(): along an angle, or towards a corner of the box.</summary>
public sealed record LinearGradient : GradientImage
{
    /// <summary>CSS angle in degrees: 0 points up, increasing clockwise; 180 (down) is the default.</summary>
    public float AngleDeg { get; init; } = 180f;

    /// <summary>The corner to end in; the angle is not used then.</summary>
    public GradientCorner Corner { get; init; }
}
