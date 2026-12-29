#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>
/// Which cells of a grid are taken while items are placed. Major counts the lines the grid adds as it fills (rows, or
/// columns with grid-auto-flow: column), minor the places inside one of them.
/// </summary>
internal sealed class GridCells(int minorCount)
{
    private readonly List<bool[]> lines = [];

    /// <summary>Places in one line.</summary>
    public int MinorCount { get; private set; } = minorCount;

    /// <summary>Lines in use.</summary>
    public int MajorCount => lines.Count;

    /// <summary>True when no cell of the area is taken; cells outside the grid are free.</summary>
    public bool IsFree(GridSpan major, GridSpan minor)
    {
        for (int i = major.Start; i < Math.Min(major.End, lines.Count); i++)
        {
            int end = Math.Min(minor.End, lines[i].Length);
            for (int j = minor.Start; j < end; j++)
                if (lines[i][j]) return false;
        }
        return true;
    }

    /// <summary>Takes an area, adding lines and places as needed.</summary>
    public void Take(GridSpan major, GridSpan minor)
    {
        Widen(minor.End);
        while (lines.Count < major.End) lines.Add(new bool[MinorCount]);
        for (int i = major.Start; i < major.End; i++)
        {
            if (lines[i].Length < minor.End)
            {
                bool[] line = lines[i];
                Array.Resize(ref line, MinorCount);
                lines[i] = line;
            }
            lines[i].AsSpan(minor.Start, minor.Length).Fill(true);
        }
    }

    /// <summary>Makes room for at least this many places in a line.</summary>
    public void Widen(int count) => MinorCount = Math.Max(MinorCount, count);
}
