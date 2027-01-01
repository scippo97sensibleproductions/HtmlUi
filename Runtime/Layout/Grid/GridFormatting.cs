#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Arranges children in columns and rows, running the stages of this folder in the order of the specification.</summary>
internal sealed class GridFormatting : IFormattingContext
{
    /// <summary>Rows in fr and align-content share out the final height.</summary>
    public bool DependsOnFinalHeight => true;

    /// <summary>The sum of the columns, once as narrow and once as wide as the content makes them.</summary>
    public SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes)
    {
        var items = GridItems.Collect(box);
        var written = new WrittenTracks(box, BoxAxis.X, float.NaN);
        var placement = new GridPlacement(items, box.Style.GridAutoFlow, written.Sizes.Count, new WrittenTracks(box, BoxAxis.Y, float.NaN).Sizes.Count, box.Style.GridTemplateAreas);
        var widths = GridContributions.Widths(boxes);
        float min = WidthFor(GridConstraint.MinContent), max = WidthFor(GridConstraint.MaxContent);
        return new(min, System.Math.Max(min, max));

        float WidthFor(GridConstraint constraint)
        {
            var columns = new GridTracks(box, BoxAxis.X, written, placement.Columns, items, float.NaN);
            new GridTrackSizing(columns, items, widths, constraint).Run(box.Style.JustifyContent);
            return BoxSizer.NonNegative(columns.SizeOf(columns.All));
        }
    }

    /// <summary>Places the items in cells, sizes the columns, then the rows, and puts the items into their areas.</summary>
    public ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        var items = GridItems.Collect(box);
        var writtenColumns = new WrittenTracks(box, BoxAxis.X, space.Width);
        var writtenRows = new WrittenTracks(box, BoxAxis.Y, space.Height);
        var placement = new GridPlacement(items, box.Style.GridAutoFlow, writtenColumns.Sizes.Count, writtenRows.Sizes.Count, box.Style.GridTemplateAreas);

        var columns = new GridTracks(box, BoxAxis.X, writtenColumns, placement.Columns, items, space.Width);
        new GridTrackSizing(columns, items, GridContributions.Widths(boxes), GridConstraint.None).Run(box.Style.JustifyContent);
        columns.Place(box.Style.JustifyContent);

        GridBaselines.Share(items, columns, boxes);
        var heights = GridContributions.Heights(boxes, columns);
        var rows = SizeRows(box, writtenRows, placement, items, heights, space.Height);
        // Percentages of a height that follows from the content are only known after the content had its say.
        if (!space.HasHeight && rows.UsesPercentages) rows = SizeRows(box, writtenRows, placement, items, heights, rows.SizeOf(rows.All));

        foreach (var item in items) GridItemPlacement.Place(item, box, columns, rows, boxes);
        float height = float.IsNaN(rows.Available) ? BoxSizer.NonNegative(rows.SizeOf(rows.All)) : rows.Available;
        GridOutOfFlow.Place(box, columns, rows, space.Width, height);
        return new(height, GridBaselines.First(items), GridBaselines.Last(items));
    }

    private static GridTracks SizeRows(
        LayoutBox box, WrittenTracks written, GridPlacement placement, List<GridItem> items, GridContributions heights, float available)
    {
        var rows = new GridTracks(box, BoxAxis.Y, written, placement.Rows, items, available);
        new GridTrackSizing(rows, items, heights, GridConstraint.None).Run(box.Style.AlignContent);
        rows.Place(box.Style.AlignContent);
        return rows;
    }
}
