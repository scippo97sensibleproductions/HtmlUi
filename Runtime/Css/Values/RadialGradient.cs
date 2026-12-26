#nullable enable
namespace HtmlUi.Css;

/// <summary>radial-gradient(): outwards from a point to the farthest corner.</summary>
public sealed record RadialGradient : GradientImage
{
    /// <summary>Center x, resolved against the box width.</summary>
    public Length CenterX { get; init; } = Length.FromPercent(50f);

    /// <summary>Center y, resolved against the box height.</summary>
    public Length CenterY { get; init; } = Length.FromPercent(50f);

    /// <summary>True for a circle ending; false ends at the farthest corner (an ellipse).</summary>
    public bool Circle { get; init; }
}
