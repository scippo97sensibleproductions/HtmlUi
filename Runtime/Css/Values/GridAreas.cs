#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>
/// The area map of <c>grid-template-areas</c>: rows of named areas (".": empty), each a rectangle.
/// <see cref="TryParse"/> refuses ragged rows and non-rectangular areas instead of guessing.
/// </summary>
public sealed record GridAreas
{
    /// <summary>No areas (grid-template-areas: none).</summary>
    public static readonly GridAreas None = new([]);

    /// <summary>Cells per row, as written.</summary>
    public ImmutableArray<ImmutableArray<string>> Rows { get; init; }

    public GridAreas(ImmutableArray<ImmutableArray<string>> rows) => Rows = rows;

    /// <summary>Parses one quoted string per row: "nav nav" "side main".</summary>
    public static bool TryParse(string text, out GridAreas areas)
    {
        areas = None;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string trimmed = text.Trim();
        if (trimmed.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        var rows = new List<ImmutableArray<string>>();
        int i = 0;
        while (i < trimmed.Length)
        {
            char c = trimmed[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c is not ('"' or '\'')) return false;
            int close = trimmed.IndexOf(c, i + 1);
            if (close < 0) return false;
            string[] cells = trimmed[(i + 1)..close].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (cells.Length == 0) return false;
            rows.Add([.. cells]);
            i = close + 1;
        }
        if (rows.Count == 0) return false;
        int width = rows[0].Length;
        foreach (var row in rows)
            if (row.Length != width) return false;
        // Every named area must fill its rectangle.
        var spans = new Dictionary<string, (int MinR, int MaxR, int MinC, int MaxC, int Count)>(StringComparer.Ordinal);
        for (int r = 0; r < rows.Count; r++)
            for (int c = 0; c < width; c++)
            {
                string cell = rows[r][c];
                if (IsEmptyCell(cell)) continue;
                if (spans.TryGetValue(cell, out var span))
                    spans[cell] = (Math.Min(span.MinR, r), Math.Max(span.MaxR, r), Math.Min(span.MinC, c), Math.Max(span.MaxC, c), span.Count + 1);
                else spans[cell] = (r, r, c, c, 1);
            }
        foreach (var span in spans.Values)
        {
            int area = (span.MaxR - span.MinR + 1) * (span.MaxC - span.MinC + 1);
            if (span.Count != area) return false;
        }
        areas = new GridAreas([.. rows]);
        return true;
    }

    /// <summary>The rectangle of one area as (column start, column length, row start, row length), or null when unknown.</summary>
    public (int Column, int ColumnLength, int Row, int RowLength)? Of(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (Rows.IsDefaultOrEmpty || name.Length == 0) return null;
        int minR = int.MaxValue, maxR = -1, minC = int.MaxValue, maxC = -1;
        for (int r = 0; r < Rows.Length; r++)
            for (int c = 0; c < Rows[r].Length; c++)
            {
                if (!string.Equals(Rows[r][c], name, StringComparison.Ordinal)) continue;
                minR = Math.Min(minR, r); maxR = Math.Max(maxR, r);
                minC = Math.Min(minC, c); maxC = Math.Max(maxC, c);
            }
        if (maxR < 0) return null;
        return (minC, maxC - minC + 1, minR, maxR - minR + 1);
    }

    private static bool IsEmptyCell(string cell)
    {
        foreach (char c in cell)
            if (c != '.') return false;
        return cell.Length > 0;
    }
}
