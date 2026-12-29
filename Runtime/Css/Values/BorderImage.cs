#nullable enable
namespace HtmlUi.Css;

/// <summary>The border-image-* values: one picture cut into nine slices and drawn in place of the border.</summary>
public sealed record BorderImage
{
    /// <summary>Initial values: no picture, so the normal border is drawn.</summary>
    public static BorderImage Initial { get; } = new();

    /// <summary>The picture or gradient; null stands for <c>none</c>.</summary>
    public CssImage? Source { get; init; }

    /// <summary>Distance of the four cuts from the edges of the picture: Px counts pixels of the picture, Percent refers to its size.</summary>
    public Edges<Length> Slice { get; init; } = new(Length.FromPercent(100f));

    /// <summary>True when the middle slice is drawn too.</summary>
    public bool IsFilled { get; init; }

    /// <summary>How thick the four sides are drawn.</summary>
    public Edges<BorderImageLength> Width { get; init; } = new(BorderImageLength.Times(1f));

    /// <summary>How far the picture reaches outside the border box.</summary>
    public Edges<BorderImageLength> Outset { get; init; } = new(BorderImageLength.Times(0f));

    /// <summary>How the top, the bottom and the middle fill their width.</summary>
    public BorderImageRepeat RepeatX { get; init; }

    /// <summary>How the left, the right and the middle fill their height.</summary>
    public BorderImageRepeat RepeatY { get; init; }
}
