#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Lays out one item in its area and aligns it there.</summary>
internal static class GridItemPlacement
{
    /// <summary>The tracks are final.</summary>
    public static void Place(GridItem item, LayoutBox container, GridTracks columns, GridTracks rows, IBoxLayout boxes)
    {
        float width = columns.SizeOf(item.Columns), height = rows.SizeOf(item.Rows);
        boxes.ResolveEdges(item.Box, width);
        item.Result = boxes.Layout(item.Box, item.InputFor(width, height));
        PlaceAlong(item, container, columns, width, item.Justify);
        PlaceAlong(item, container, rows, height, item.Align);
    }

    /// <summary>Auto margins take the free space first; what is left goes by the alignment.</summary>
    private static void PlaceAlong(GridItem item, LayoutBox container, GridTracks tracks, float area, Align align)
    {
        var axis = tracks.Axis;
        var box = item.Box;
        float start = axis.MarginStart(box), end = axis.MarginEnd(box);
        float free = area - axis.SizeOf(box) - start - end;
        if (item.HasAutoMargin(axis))
        {
            bool startAuto = axis.IsMarginStartAuto(box), endAuto = axis.IsMarginEndAuto(box);
            float share = Math.Max(0f, free) / (startAuto && endAuto ? 2f : 1f);
            if (startAuto) start = share;
            if (endAuto) end = share;
            free = 0f;
        }
        float shift = align switch
        {
            Align.End => free,
            Align.Center => free / 2f,
            Align.Baseline when !axis.Horizontal => item.BaselineShift,
            _ => 0f,
        };
        axis.SetMargins(box, start, end);
        axis.SetPosition(box, axis.ContentStart(container) + tracks.List[item.SpanOn(axis).Start].Position + start + shift);
    }
}
