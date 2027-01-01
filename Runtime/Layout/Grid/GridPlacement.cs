#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// Gives every item its cells (CSS Grid 8.5) and says how many tracks the grid has. Lead is the number of tracks that
/// were added before the written ones.
/// </summary>
internal sealed class GridPlacement
{
    private readonly bool byColumn;
    private readonly bool dense;
    private readonly bool rtl;
    private readonly List<(GridItem Item, GridRequest Major, GridRequest Minor)> open;
    private readonly GridCells cells;

    /// <summary>Tracks along the width.</summary>
    public (int Lead, int Count) Columns { get; }

    /// <summary>Tracks along the height.</summary>
    public (int Lead, int Count) Rows { get; }

    /// <summary>Sets Columns and Rows of the items, which come in their order.</summary>
    public GridPlacement(List<GridItem> items, GridAutoFlow flow, int writtenColumns, int writtenRows)
        : this(items, flow, writtenColumns, writtenRows, GridAreas.None) { }

    /// <summary>With named areas: the grid has at least as many written tracks as the area map has cells.</summary>
    public GridPlacement(List<GridItem> items, GridAutoFlow flow, int writtenColumns, int writtenRows, GridAreas areas)
    {
        byColumn = flow is GridAutoFlow.Column or GridAutoFlow.ColumnDense;
        dense = flow is GridAutoFlow.RowDense or GridAutoFlow.ColumnDense;
        rtl = items.Count > 0 && items[0].Box.Parent?.Style.Direction == Direction.Rtl;
        open = new(items.Count);
        if (!areas.Rows.IsDefaultOrEmpty)
        {
            writtenRows = Math.Max(writtenRows, areas.Rows.Length);
            writtenColumns = Math.Max(writtenColumns, areas.Rows[0].Length);
        }
        int majorLead = 0, minorLead = 0;
        foreach (var item in items)
        {
            var style = item.Box.Style;
            var column = AreaRequest(style.GridArea, areas, columnAxis: true) ?? GridRequest.Of(style.GridColumnStart, style.GridColumnEnd, writtenColumns);
            var row = AreaRequest(style.GridArea, areas, columnAxis: false) ?? GridRequest.Of(style.GridRowStart, style.GridRowEnd, writtenRows);
            var (major, minor) = byColumn ? (column, row) : (row, column);
            majorLead = Math.Max(majorLead, -(major.Start ?? 0));
            minorLead = Math.Max(minorLead, -(minor.Start ?? 0));
            open.Add((Item: item, Major: major, Minor: minor));
        }
        for (int i = 0; i < open.Count; i++)
        {
            var (item, major, minor) = open[i];
            open[i] = (item, major with { Start = major.Start + majorLead }, minor with { Start = minor.Start + minorLead });
        }

        var (writtenMajor, writtenMinor) = byColumn ? (writtenColumns, writtenRows) : (writtenRows, writtenColumns);
        cells = new GridCells(minorLead + writtenMinor);
        PlaceFixed();
        PlaceInLines();
        foreach (var (_, _, minor) in open) cells.Widen((minor.Start ?? 0) + minor.Length);
        PlaceOthers();

        var majorTracks = (majorLead, Math.Max(cells.MajorCount, majorLead + writtenMajor));
        var minorTracks = (minorLead, cells.MinorCount);
        (Columns, Rows) = byColumn ? (majorTracks, minorTracks) : (minorTracks, majorTracks);
        if (rtl)
        {
            foreach (var item in items) item.Columns = Mirror(item.Columns, Columns.Count);
        }
    }

    /// <summary>The fixed request of a named area on one axis, or null when the item names none or an unknown one.</summary>
    private static GridRequest? AreaRequest(string name, GridAreas areas, bool columnAxis)
    {
        if (name.Length == 0 || areas.Of(name) is not { } area) return null;
        return columnAxis ? new GridRequest(area.Column, area.ColumnLength) : new GridRequest(area.Row, area.RowLength);
    }

    /// <summary>First the items that name both places; they may overlap.</summary>
    private void PlaceFixed()
    {
        foreach (var (item, major, minor) in open)
            if (major.Start is { } line && minor.Start is { } place) Put(item, new(line, major.Length), new(place, minor.Length));
        open.RemoveAll(static entry => entry.Major.Start != null && entry.Minor.Start != null);
    }

    /// <summary>Then the items that name their line; without dense they never go back in it.</summary>
    private void PlaceInLines()
    {
        Dictionary<int, int> pens = [];
        foreach (var (item, major, minor) in open)
        {
            if (major.Start is not { } line) continue;
            var lines = new GridSpan(line, major.Length);
            var places = new GridSpan(dense ? 0 : pens.GetValueOrDefault(line), minor.Length);
            while (!cells.IsFree(lines, places)) places = places with { Start = places.Start + 1 };
            pens[line] = places.End;
            Put(item, lines, places);
        }
        open.RemoveAll(static entry => entry.Major.Start != null);
    }

    /// <summary>Last the items that go where the pen finds room for them.</summary>
    private void PlaceOthers()
    {
        int line = 0, place = 0;
        foreach (var (item, major, minor) in open)
        {
            if (dense) (line, place) = (0, 0);
            if (minor.Start is { } wanted)
            {
                if (wanted < place) line++;
                place = wanted;
                while (!cells.IsFree(new(line, major.Length), new(place, minor.Length))) line++;
            }
            else
            {
                while (place + minor.Length > cells.MinorCount || !cells.IsFree(new(line, major.Length), new(place, minor.Length)))
                {
                    if (++place + minor.Length <= cells.MinorCount) continue;
                    (line, place) = (line + 1, 0);
                }
            }
            Put(item, new(line, major.Length), new(place, minor.Length));
        }
    }

    /// <summary>Mirrors a column span in an RTL grid: start counts from the right edge.</summary>
    private static GridSpan Mirror(in GridSpan span, int total)
        => total <= 0 ? span : new GridSpan(Math.Max(0, total - span.End), span.Length);

    private void Put(GridItem item, GridSpan major, GridSpan minor)
    {
        cells.Take(major, minor);
        (item.Columns, item.Rows) = byColumn ? (major, minor) : (minor, major);
    }
}
