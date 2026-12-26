#nullable enable
namespace HtmlUi.Layout;

/// <summary>A padding box in absolute coordinates, the rectangle insets and margins resolve against.</summary>
internal readonly record struct ContainingBlock(float X, float Y, float Width, float Height)
{
    /// <summary>The padding box of a box whose border box is at (x, y); sizes are clamped to stay non-negative.</summary>
    internal static ContainingBlock Of(LayoutBox box, float x, float y) => new(
        BoxSizer.Finite(x + box.Border.Left),
        BoxSizer.Finite(y + box.Border.Top),
        BoxSizer.NonNegative(box.Width - box.Border.Left - box.Border.Right),
        BoxSizer.NonNegative(box.Height - box.Border.Top - box.Border.Bottom));

    /// <summary>The block's start coordinate along an axis.</summary>
    internal float Start(BoxAxis axis) => axis.Pick(X, Y);

    /// <summary>The block's size along an axis.</summary>
    internal float Size(BoxAxis axis) => axis.Pick(Width, Height);
}
