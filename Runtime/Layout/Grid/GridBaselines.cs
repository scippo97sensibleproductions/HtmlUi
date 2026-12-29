#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Baselines that items share in a row, and the ones the grid shows to the outside.</summary>
internal static class GridBaselines
{
    /// <summary>Sets how far the items with align-self: baseline move down in their rows, which makes the rows higher.</summary>
    public static void Share(List<GridItem> items, GridTracks columns, IBoxLayout boxes)
    {
        Dictionary<int, float> lowest = [];
        foreach (var item in items)
        {
            if (!item.SharesBaseline) continue;
            float width = columns.SizeOf(item.Columns);
            boxes.ResolveEdges(item.Box, width);
            var result = boxes.Probe(item.Box, item.InputFor(width, float.NaN));
            item.Baseline = BoxAxis.Y.MarginStart(item.Box) + (result.FirstBaseline ?? result.Height);
            lowest[item.Rows.Start] = Math.Max(lowest.GetValueOrDefault(item.Rows.Start), item.Baseline);
        }
        foreach (var item in items)
            if (item.SharesBaseline) item.BaselineShift = lowest[item.Rows.Start] - item.Baseline;
    }

    /// <summary>Baseline of the first row with items, from the top of the container.</summary>
    public static float? First(List<GridItem> items)
    {
        GridItem? first = null;
        foreach (var item in items)
        {
            if (first == null || item.Rows.Start < first.Rows.Start) first = item;
            else if (item.Rows.Start == first.Rows.Start && Precedes(item, first)) first = item;
        }
        return first == null ? null : first.Box.FlowY + (first.Result.FirstBaseline ?? first.Box.Height);
    }

    /// <summary>Baseline of the last item of the last row with items.</summary>
    public static float? Last(List<GridItem> items)
    {
        GridItem? last = null;
        foreach (var item in items)
            if (last == null || item.Rows.End > last.Rows.End || (item.Rows.End == last.Rows.End && item.Columns.Start >= last.Columns.Start)) last = item;
        return last == null ? null : last.Box.FlowY + (last.Result.LastBaseline ?? last.Box.Height);
    }

    /// <summary>In one row the items that share a baseline speak for it, else the leftmost one.</summary>
    private static bool Precedes(GridItem item, GridItem other)
        => item.SharesBaseline != other.SharesBaseline ? item.SharesBaseline : item.Columns.Start < other.Columns.Start;
}
