#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// Arranges a table: captions above, then rows grouped by thead/tbody/tfoot order, cells laid out
/// in shared columns (colspan/rowspan honoured). Column widths come from the widest cell in each
/// column; a table wider than its space keeps those widths and overflows.
/// </summary>
internal sealed class TableFormatting : IFormattingContext
{
    /// <summary>Row heights follow from the tallest cell, so the final height matters.</summary>
    public bool DependsOnFinalHeight => true;

    /// <summary>Sum of the widest cells per column, both measures.</summary>
    public SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes)
    {
        var table = Collect(box);
        int columns = ColumnCount(table);
        float min = 0f, max = 0f;
        for (int c = 0; c < columns; c++)
        {
            float columnMin = 0f, columnMax = 0f;
            foreach (var cell in table.Cells)
            {
                if (cell.Column != c || cell.ColSpan != 1) continue;
                var range = boxes.Measure(cell.Box);
                columnMin = Math.Max(columnMin, range.Min);
                columnMax = Math.Max(columnMax, range.Max);
            }
            min += columnMin;
            max += columnMax;
        }
        float spacing = TableData.SpacingFor(box) * (columns + 1);
        return new(min + spacing, Math.Max(min + spacing, max + spacing));
    }

    /// <summary>Sizes columns, lays out each cell at its column width, and stacks the rows.</summary>
    public ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        var table = Collect(box);
        int columns = ColumnCount(table);
        float spacing = TableData.SpacingFor(box);
        float available = Math.Max(0f, space.Width - spacing * (columns + 1));
        float[] widths = ColumnWidths(table, columns, available, spacing, boxes);
        float[] columnX = new float[columns + 1];
        for (int c = 0; c < columns; c++) columnX[c + 1] = columnX[c] + widths[c] + spacing;

        float y = box.ContentY + spacing;
        float? first = null, last = null;
        var rowHeights = new Dictionary<Row, float>();
        // First pass: layout each cell at its final width to learn row heights (rowspan cells contribute to their first row).
        foreach (var cell in table.Cells)
        {
            float w = 0f;
            for (int c = cell.Column; c < cell.Column + cell.ColSpan && c < columns; c++) w += widths[c] + (c > cell.Column ? spacing : 0f);
            boxes.ResolveEdges(cell.Box, w);
            cell.Result = boxes.Layout(cell.Box, new LayoutInput(w, float.NaN, w, WidthMode.ShrinkToFit));
            rowHeights[cell.Row] = Math.Max(rowHeights.GetValueOrDefault(cell.Row), cell.Result.Height);
        }
        foreach (var row in table.Rows)
        {
            float height = rowHeights.TryGetValue(row, out float stored) ? stored : 0f;
            foreach (var cell in row.Cells)
            {
                float x = box.ContentX + spacing + columnX[cell.Column];
                cell.Box.X = x;
                cell.Box.Y = y;
                cell.Box.Height = height;
            }
            row.Box.X = box.ContentX;
            row.Box.Y = y;
            row.Box.Width = box.Width;
            row.Box.Height = height;
            first ??= y + (row.BaseLine ?? 0f);
            last = y + height;
            y += height + spacing;
        }
        foreach (var caption in table.Captions)
        {
            caption.Box.X = box.ContentX;
            caption.Box.Y = box.ContentY;
        }
        float total = table.Rows.Count == 0 && table.Captions.Count == 0 ? 0f : Math.Max(0f, y - spacing - box.ContentY);
        if (table.Captions.Count > 0)
        {
            float captionHeight = 0f;
            foreach (var caption in table.Captions) captionHeight = Math.Max(captionHeight, caption.Box.Height);
            total += captionHeight;
        }
        return new(total, first, last, CollapsesThrough: table.Rows.Count == 0 && table.Captions.Count == 0);
    }

    private static float[] ColumnWidths(TableData table, int columns, float available, float spacing, IBoxLayout boxes)
    {
        var widths = new float[columns];
        var minimums = new float[columns];
        for (int c = 0; c < columns; c++)
        {
            float widest = 0f, narrowest = 0f;
            foreach (var cell in table.Cells)
            {
                if (cell.Column != c || cell.ColSpan != 1) continue;
                var range = boxes.Measure(cell.Box);
                widest = Math.Max(widest, range.Max);
                narrowest = Math.Max(narrowest, range.Min);
            }
            widths[c] = widest;
            minimums[c] = narrowest;
        }
        // Spanning cells widen their columns when the span is narrower than the cell.
        foreach (var cell in table.Cells)
        {
            if (cell.ColSpan <= 1) continue;
            float span = 0f;
            for (int c = cell.Column; c < cell.Column + cell.ColSpan && c < columns; c++) span += widths[c] + spacing;
            float need = boxes.Measure(cell.Box).Max;
            if (span < need && cell.Column + cell.ColSpan <= columns)
            {
                float extra = (need - span) / cell.ColSpan;
                for (int c = cell.Column; c < cell.Column + cell.ColSpan; c++) widths[c] += extra;
            }
        }
        float total = 0f;
        foreach (float w in widths) total += w;
        if (total > available && total > 0f)
        {
            float shrinkable = total - Sum(minimums);
            float over = total - available;
            if (shrinkable > 0f)
            {
                for (int c = 0; c < columns; c++)
                    widths[c] -= Math.Min(widths[c] - minimums[c], over * (widths[c] - minimums[c]) / shrinkable);
            }
        }
        return widths;
    }

    private static float Sum(float[] values)
    {
        float sum = 0f;
        foreach (float v in values) sum += v;
        return sum;
    }

    private static int ColumnCount(TableData table)
    {
        int count = 0;
        foreach (var cell in table.Cells) count = Math.Max(count, cell.Column + cell.ColSpan);
        return count;
    }

    private sealed record Row(LayoutBox Box, List<Cell> Cells)
    {
        public float? BaseLine { get; set; }
    }

    private sealed class Cell(LayoutBox box, Row row, int column, int colSpan, int rowSpan)
    {
        public LayoutBox Box { get; } = box;
        public Row Row { get; } = row;
        public int Column { get; } = column;
        public int ColSpan { get; } = colSpan;
        public int RowSpan { get; } = rowSpan;
        public BoxResult Result { get; set; }
    }

    private sealed class TableData
    {
        public List<Row> Rows { get; } = [];
        public List<Cell> Cells { get; } = [];
        public List<(LayoutBox Box, float Height)> Captions { get; } = [];

        public static float SpacingFor(LayoutBox box)
        {
            if (box.Style.BorderCollapse) return 0f;
            float spacing = box.Style.BorderSpacing.Resolve(0f, 0f);
            return spacing > 0f ? spacing : 2f;
        }
    }

    private static TableData Collect(LayoutBox box)
    {
        var data = new TableData();
        var occupied = new Dictionary<(int Row, int Col), bool>();
        int rowIndex = 0;
        void AddRow(LayoutBox rowBox)
        {
            var row = new Row(rowBox, []);
            data.Rows.Add(row);
            int column = 0;
            foreach (LayoutBox cellBox in rowBox.ChildList)
            {
                if (cellBox.Kind != BoxKind.Element || cellBox.Display != Display.TableCell) continue;
                while (occupied.ContainsKey((rowIndex, column))) column++;
                int colSpan = SpanOf(cellBox, "colspan");
                int rowSpan = SpanOf(cellBox, "rowspan");
                var cell = new Cell(cellBox, row, column, colSpan, rowSpan);
                row.Cells.Add(cell);
                data.Cells.Add(cell);
                for (int r = rowIndex; r < rowIndex + rowSpan; r++)
                    for (int c = column; c < column + colSpan; c++)
                        occupied[(r, c)] = true;
                column += colSpan;
            }
            rowIndex++;
        }

        foreach (LayoutBox child in box.ChildList)
        {
            if (child.Kind != BoxKind.Element) continue;
            if (child.Display == Display.TableCaption) data.Captions.Add((child, child.Height));
            else if (child.Display is Display.TableRowGroup or Display.TableHeaderGroup or Display.TableFooterGroup)
            {
                foreach (LayoutBox rowBox in child.ChildList)
                    if (rowBox.Display == Display.TableRow) AddRow(rowBox);
            }
            else if (child.Display == Display.TableRow) AddRow(child);
            else if (child.Display == Display.TableCell)
            {
                // A stray cell gets its own row.
                var row = new Row(child.Parent ?? child, []);
                data.Rows.Add(row);
                data.Cells.Add(new Cell(child, row, 0, SpanOf(child, "colspan"), SpanOf(child, "rowspan")));
                row.Cells.Add(data.Cells[^1]);
                rowIndex++;
            }
        }
        return data;

        static int SpanOf(LayoutBox cellBox, string attribute)
        {
            if (cellBox.Element is not { } element) return 1;
            return int.TryParse(element.GetAttribute(attribute), out int span) && span > 0 ? span : 1;
        }
    }
}
