#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>One child of a grid while the grid is laid out.</summary>
internal sealed class GridItem(LayoutBox box, Align justify, Align align)
{
    /// <summary>The item's box.</summary>
    public LayoutBox Box => box;

    /// <summary>Horizontal alignment in its area; normal depends on the kind of box.</summary>
    public Align Justify => justify;

    /// <summary>Vertical alignment in its area.</summary>
    public Align Align => align;

    /// <summary>Columns the item covers.</summary>
    public GridSpan Columns { get; set; }

    /// <summary>Rows the item covers.</summary>
    public GridSpan Rows { get; set; }

    /// <summary>From the top border edge to the first baseline.</summary>
    public float Baseline { get; set; }

    /// <summary>How far the item moves down to stand on the common baseline of its row.</summary>
    public float BaselineShift { get; set; }

    /// <summary>What the final layout returned.</summary>
    public BoxResult Result { get; set; }

    /// <summary>True when the item stands on the common baseline of its first row.</summary>
    public bool SharesBaseline => align == Align.Baseline && !HasAutoMargin(BoxAxis.Y);

    /// <summary>The tracks the item covers along an axis.</summary>
    public GridSpan SpanOn(BoxAxis axis) => axis.Horizontal ? Columns : Rows;

    /// <summary>True when an auto margin takes the free space along the axis, so that alignment has none.</summary>
    public bool HasAutoMargin(BoxAxis axis) => axis.IsMarginStartAuto(box) || axis.IsMarginEndAuto(box);

    /// <summary>
    /// True when the item takes the whole size of its area. Pictures only do so when told to, and a box with an aspect
    /// ratio takes the width and lets its height follow.
    /// </summary>
    public bool Fills(BoxAxis axis)
    {
        var style = box.Style;
        if (!(axis.Horizontal ? style.Width : style.Height).IsAuto || HasAutoMargin(axis)) return false;
        var alignment = axis.Horizontal ? justify : align;
        if (alignment != Align.Normal) return alignment == Align.Stretch;
        if (box.Replaced != null) return false;
        return SizeRatio.Of(box) is null || (axis.Horizontal && style.Height.Kind != LengthKind.Value);
    }

    /// <summary>
    /// Layout input for an area; a NaN height is not known yet. The margins of the box are resolved against the width of the area.
    /// </summary>
    public LayoutInput InputFor(float width, float height) => new(
        width, height, width, WidthMode.ShrinkToFit,
        Fills(BoxAxis.X) ? FilledSize(BoxAxis.X, width) : null,
        Fills(BoxAxis.Y) && !float.IsNaN(height) ? FilledSize(BoxAxis.Y, height) : null);

    private float FilledSize(BoxAxis axis, float area)
        => axis.Clamp(box, BoxSizer.NonNegative(area - axis.MarginStart(box) - axis.MarginEnd(box)), area);
}
