#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Where a child wants to be along one axis. Start counts from the first written track and may be negative; null leaves the place open.</summary>
internal readonly record struct GridRequest(int? Start, int Length)
{
    /// <summary>Reads the two edges of a child in a grid with this many written tracks.</summary>
    public static GridRequest Of(GridLine start, GridLine end, int written)
    {
        int? from = IndexOf(start, written), to = IndexOf(end, written);
        if (from is { } a && to is { } b)
            return a == b ? new(a, 1) : new(Math.Min(a, b), Math.Abs(b - a));
        int length = start.Kind == GridLineKind.Span ? start.Number : end.Kind == GridLineKind.Span ? end.Number : 1;
        return new(from ?? to - length, length);
    }

    /// <summary>The number of tracks before a line; null for an edge without a line.</summary>
    public static int? IndexOf(GridLine line, int written)
        => line.Kind != GridLineKind.Line ? null : line.Number > 0 ? line.Number - 1 : written + 1 + line.Number;
}
