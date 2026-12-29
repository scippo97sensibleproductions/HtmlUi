#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// How much room the items need along one axis, margins included. Widths come first; heights follow from the columns,
/// which are final then. Every item is measured at most once.
/// </summary>
internal sealed class GridContributions
{
    private readonly record struct Need(float Min, float Max, float Edges, float Margins);

    private readonly IBoxLayout boxes;
    private readonly BoxAxis axis;
    private readonly GridTracks? columns;
    private readonly Dictionary<GridItem, Need> needs = [];

    private GridContributions(IBoxLayout boxes, BoxAxis axis, GridTracks? columns) => (this.boxes, this.axis, this.columns) = (boxes, axis, columns);

    /// <summary>Widths of the items.</summary>
    public static GridContributions Widths(IBoxLayout boxes) => new(boxes, BoxAxis.X, null);

    /// <summary>Heights of the items in these columns.</summary>
    public static GridContributions Heights(IBoxLayout boxes, GridTracks columns) => new(boxes, BoxAxis.Y, columns);

    /// <summary>Smallest size without overflow.</summary>
    public float MinContent(GridItem item) => NeedOf(item).Min;

    /// <summary>Size the item takes when there is room.</summary>
    public float MaxContent(GridItem item) => NeedOf(item).Max;

    /// <summary>The size an item insists on: less than its content for boxes that clip or that share the free space with several tracks.</summary>
    public float Minimum(GridItem item, GridTracks tracks)
    {
        var need = NeedOf(item);
        var style = item.Box.Style;
        Length size = axis.Horizontal ? style.Width : style.Height;
        if (!size.IsAuto && size.Percent == 0f) return need.Min;
        if (axis.MinOf(style).Kind == LengthKind.Value)
            return Math.Max(need.Edges, axis.Clamp(item.Box, need.Edges, float.NaN)) + need.Margins;
        if (axis.OverflowOf(style) != Overflow.Visible || !HasContentMinimum(item, tracks)) return need.Edges + need.Margins;
        return Math.Max(need.Edges + need.Margins, Math.Min(need.Min, FixedLimit(item, tracks)));
    }

    /// <summary>The sum of the largest sizes of the item's tracks; infinite unless all are lengths.</summary>
    public float FixedLimit(GridItem item, GridTracks tracks)
    {
        var span = item.SpanOn(axis);
        float limit = tracks.GapsIn(span);
        for (int i = span.Start; i < span.End; i++)
        {
            var track = tracks.List[i];
            if (track.Flex != null || track.HasContentMax) return float.PositiveInfinity;
            limit += track.Max.Px;
        }
        return limit;
    }

    /// <summary>True when at least one track is auto and none of several is flexible.</summary>
    private bool HasContentMinimum(GridItem item, GridTracks tracks)
    {
        var span = item.SpanOn(axis);
        bool hasAuto = false;
        for (int i = span.Start; i < span.End; i++)
        {
            if (span.Length > 1 && tracks.List[i].Flex != null) return false;
            hasAuto |= tracks.List[i].Min.IsAuto;
        }
        return hasAuto;
    }

    private Need NeedOf(GridItem item)
    {
        if (needs.TryGetValue(item, out var need)) return need;
        return needs[item] = columns == null ? WidthOf(item) : HeightOf(item, columns);
    }

    /// <summary>Percentages in edges count as 0, because the width they refer to is what is looked for.</summary>
    private Need WidthOf(GridItem item)
    {
        boxes.ResolveEdges(item.Box, 0f);
        float edges = axis.EdgesOf(item.Box), margins = axis.MarginStart(item.Box) + axis.MarginEnd(item.Box);
        var range = boxes.Measure(item.Box);
        return new(range.Min + margins, range.Max + margins, edges, margins);
    }

    private Need HeightOf(GridItem item, GridTracks columns)
    {
        float width = columns.SizeOf(item.Columns);
        boxes.ResolveEdges(item.Box, width);
        float edges = axis.EdgesOf(item.Box), margins = axis.MarginStart(item.Box) + axis.MarginEnd(item.Box) + item.BaselineShift;
        float height = boxes.Probe(item.Box, item.InputFor(width, float.NaN)).Height + margins;
        return new(height, height, edges, margins);
    }
}
