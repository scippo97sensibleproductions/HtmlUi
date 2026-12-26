#nullable enable
namespace HtmlUi.Css;

/// <summary>conic-gradient(): around a point, starting at an angle.</summary>
public sealed record ConicGradient : GradientImage
{
    /// <summary>Center x, resolved against the box width.</summary>
    public Length CenterX { get; init; } = Length.FromPercent(50f);

    /// <summary>Center y, resolved against the box height.</summary>
    public Length CenterY { get; init; } = Length.FromPercent(50f);

    /// <summary>Start angle in degrees; 0 points up and increases clockwise.</summary>
    public float AngleDeg { get; init; }
}
