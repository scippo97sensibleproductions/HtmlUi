#nullable enable
using System;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>A layer waiting to be painted, with the state it was reached with. TreeOrder decides between equal z-indexes.</summary>
internal readonly record struct LayeredBox(LayoutBox Box, PaintState State, int ZIndex, int TreeOrder)
{
    /// <summary>Z-index first, tree order as the tiebreak.</summary>
    public static Comparison<LayeredBox> ByOrder { get; } = static (a, b)
        => a.ZIndex != b.ZIndex ? a.ZIndex.CompareTo(b.ZIndex) : a.TreeOrder.CompareTo(b.TreeOrder);
}
