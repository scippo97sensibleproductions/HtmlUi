#nullable enable
namespace HtmlUi.Css;

/// <summary>Four corner radii in CSS order, kept separate from Edges because the order differs.</summary>
public readonly record struct Corners<T>(T TopLeft, T TopRight, T BottomRight, T BottomLeft)
{
    /// <summary>The same value everywhere.</summary>
    public Corners(T value) : this(value, value, value, value) { }
}
