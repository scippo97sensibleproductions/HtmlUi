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
    /// <summary>Hard cap on placed tracks per axis and on total cells; written tracks are capped at parse time,
    /// but placed tracks (line 1000 + span 1000, repeated by many items) must not allocate unbounded memory.</summary>
    internal const int MaxPlacedTracks = 2002;
    internal const long MaxCells = 4_000_000;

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

    /// <summary>Takes an area, adding lines and places as needed. An area past the caps is truncated, never allocated.</summary>
    public void Take(GridSpan major, GridSpan minor)
    {
        minor = Clamp(minor);
        major = Clamp(major);
        if (minor.Length <= 0 || major.Length <= 0) return;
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

    /// <summary>Makes room for at least this many places in a line (capped like <see cref="Take"/>).</summary>
    public void Widen(int count) => MinorCount = Math.Min(Math.Max(MinorCount, count), MaxPlacedTracks);

    /// <summary>Clamps a span to the placed-track cap without moving its start.</summary>
    private static GridSpan Clamp(GridSpan span)
    {
        int start = Math.Clamp(span.Start, 0, MaxPlacedTracks);
        int length = Math.Clamp(span.Length, 0, MaxPlacedTracks - start);
        return new GridSpan(start, length);
    }
}
