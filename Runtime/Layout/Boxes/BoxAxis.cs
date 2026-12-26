#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Reads and writes one dimension of a box, so that layout rules are written once for both.</summary>
internal readonly record struct BoxAxis(bool Horizontal)
{
    /// <summary>Horizontal axis (x / width).</summary>
    public static BoxAxis X => new(true);

    /// <summary>Vertical axis (y / height).</summary>
    public static BoxAxis Y => new(false);

    /// <summary>The other dimension.</summary>
    public BoxAxis Other => new(!Horizontal);

    /// <summary>Returns the value belonging to this axis.</summary>
    public float Pick(float x, float y) => Horizontal ? x : y;

    /// <summary>Used size of a box along this axis.</summary>
    public float SizeOf(LayoutBox box) => Pick(box.Width, box.Height);

    /// <summary>Used size of a layout result along this axis.</summary>
    public float SizeOf(in BoxResult result) => Pick(result.Width, result.Height);

    /// <summary>Padding and border of both sides.</summary>
    public float EdgesOf(LayoutBox box) => Pick(box.EdgesX, box.EdgesY);

    /// <summary>Content-box offset from the border-box origin along this axis.</summary>
    public float ContentStart(LayoutBox box) => Pick(box.ContentX, box.ContentY);

    /// <summary>Flex gap along this axis, resolved against the container's content size.</summary>
    public float Gap(ComputedStyle style, float contentSize)
        => BoxSizer.NonNegative((Horizontal ? style.ColumnGap : style.RowGap).Resolve(BoxSizer.Finite(contentSize), 0f));

    /// <summary>Used margin at the start edge.</summary>
    public float MarginStart(LayoutBox box) => Pick(box.Margin.Left, box.Margin.Top);

    /// <summary>Used margin at the end edge.</summary>
    public float MarginEnd(LayoutBox box) => Pick(box.Margin.Right, box.Margin.Bottom);
    public bool IsMarginStartAuto(LayoutBox box) => (Horizontal ? box.Style.Margin.Left : box.Style.Margin.Top).IsAuto;
    public bool IsMarginEndAuto(LayoutBox box) => (Horizontal ? box.Style.Margin.Right : box.Style.Margin.Bottom).IsAuto;
    public Length InsetStart(ComputedStyle style) => Horizontal ? style.Inset.Left : style.Inset.Top;
    public Length InsetEnd(ComputedStyle style) => Horizontal ? style.Inset.Right : style.Inset.Bottom;
    public Length MinOf(ComputedStyle style) => Horizontal ? style.MinWidth : style.MinHeight;
    public Overflow OverflowOf(ComputedStyle style) => Horizontal ? style.OverflowX : style.OverflowY;

    /// <summary>The style's own size as a border-box size; null when automatic or a percentage of an unknown (NaN) size.</summary>
    public float? Specified(LayoutBox box, float containing)
        => Horizontal ? BoxSizer.SpecifiedWidth(box, containing) : BoxSizer.SpecifiedHeight(box, containing);

    /// <summary>A border-box size limited by the style's minimum and maximum.</summary>
    public float Clamp(LayoutBox box, float size, float containing)
        => Horizontal ? BoxSizer.ClampWidth(box, size, containing) : BoxSizer.ClampHeight(box, size, containing);

    /// <summary>Sets the flow position along this axis (non-finite values become 0).</summary>
    public void SetPosition(LayoutBox box, float value)
    {
        if (Horizontal) box.X = BoxSizer.Finite(value);
        else box.Y = BoxSizer.Finite(value);
    }

    /// <summary>Writes the used margins, for example after auto margins took their share.</summary>
    public void SetMargins(LayoutBox box, float start, float end)
    {
        var m = box.Margin;
        box.Margin = Horizontal ? new(m.Top, end, m.Bottom, start) : new(start, m.Right, end, m.Left);
    }
}
