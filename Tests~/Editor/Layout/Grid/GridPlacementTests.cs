using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Grid;

/// <summary>Which cells the children of a grid get.</summary>
internal sealed class GridPlacementTests
{
    private static GridItem Item(GridLine column, GridLine columnEnd, GridLine row = default, GridLine rowEnd = default)
        => new(TestBoxes.Box(Display.Block, s => (s.GridColumnStart, s.GridColumnEnd, s.GridRowStart, s.GridRowEnd) = (column, columnEnd, row, rowEnd)), Align.Normal, Align.Normal);

    private static GridItem Wide(int columns) => Item(GridLine.Span(columns), GridLine.Auto);

    /// <summary>Column and row of every item, both from 0.</summary>
    private static string Cells(IEnumerable<GridItem> items) => string.Join(" ", items.Select(i => $"{i.Columns.Start},{i.Rows.Start}"));

    private static GridPlacement Place(List<GridItem> items, GridAutoFlow flow = GridAutoFlow.Row, int columns = 3, int rows = 1) => new(items, flow, columns, rows);

    [TestCase(GridAutoFlow.Row, "0,0 0,1 2,1 0,2")]
    [TestCase(GridAutoFlow.RowDense, "0,0 0,1 2,0 2,1")]
    public void OnlyDenseFillsHoles(GridAutoFlow flow, string expected)
    {
        List<GridItem> items = [Wide(2), Wide(2), Wide(1), Wide(1)];
        Place(items, flow);
        Assert.AreEqual(expected, Cells(items));
    }

    [Test] public void ColumnsFillFromTopToBottom()
    {
        List<GridItem> items = [Wide(1), Wide(1), Wide(1)];
        var placement = Place(items, GridAutoFlow.Column, columns: 1, rows: 2);
        Assert.AreEqual("0,0 0,1 1,0", Cells(items));
        Assert.AreEqual((2, 2), (placement.Columns.Count, placement.Rows.Count));
    }

    [Test] public void LinesBeforeTheFirstAddTracksInFront()
    {
        List<GridItem> items = [Item(GridLine.At(-6), GridLine.Auto, GridLine.At(1)), Wide(1)];
        var placement = Place(items);
        Assert.AreEqual((2, 5), placement.Columns);
        Assert.AreEqual("0,0 1,0", Cells(items));
    }

    [TestCase(4, 2, 1, 2)]
    [TestCase(2, 2, 1, 1)]
    [TestCase(1, -1, 0, 3)]
    public void TwoLines(int start, int end, int column, int length)
        => Assert.AreEqual(new GridRequest(column, length), GridRequest.Of(GridLine.At(start), GridLine.At(end), 3));

    [Test] public void ASpanCountsBackFromTheEndLine()
        => Assert.AreEqual(new GridRequest(1, 2), GridRequest.Of(GridLine.Span(2), GridLine.At(-1), 3));

    [Test] public void AnItemWiderThanTheGridAddsColumns()
    {
        List<GridItem> items = [Wide(1), Wide(5), Wide(1)];
        Assert.AreEqual((0, 5), Place(items).Columns);
        Assert.AreEqual("0,0 0,1 0,2", Cells(items));
    }

    /// <summary>Automatic places are free ones inside the grid, whatever the flow.</summary>
    [Test] public void RandomItemsNeverOverlap([Range(1, 8)] int seed)
    {
        var random = new SeededRandom(seed);
        foreach (var flow in Enum.GetValues<GridAutoFlow>())
        {
            List<GridItem> items = [];
            for (int i = 0; i < 40; i++)
                items.Add(Item(random.Next(4) == 0 ? GridLine.At(random.Next(1, 5)) : GridLine.Auto, GridLine.Span(random.Next(1, 4)), GridLine.Auto, GridLine.Span(random.Next(1, 4))));
            var placement = Place(items, flow, 4, 4);
            var taken = new HashSet<(int, int)>();
            foreach (var item in items)
                for (int x = item.Columns.Start; x < item.Columns.End; x++)
                    for (int y = item.Rows.Start; y < item.Rows.End; y++)
                    {
                        Assert.IsTrue(taken.Add((x, y)), $"{flow}: {x},{y} is taken twice");
                        Assert.IsTrue(x < placement.Columns.Count && y < placement.Rows.Count);
                    }
        }
    }
}
