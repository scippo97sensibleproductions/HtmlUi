#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// The tiles that fill one slice along one axis. Each tile has three pieces, because the sampler mixes neighbouring
/// texels: up to the centre of its first texel and from the centre of its last one a tile shows one colour,
/// so the slice beside it in the picture never shines through.
/// </summary>
internal readonly record struct SliceRun(float From, float To, SliceSource Source, float First, float Tile, float Step, int Count, float EdgeFrom, float EdgeTo)
{
    /// <summary>Most tiles along one side.</summary>
    public const int MaxTiles = 512;

    private const int PiecesPerTile = 3;

    /// <summary>Corners lie on this grid, on which floats add up exactly. Neighbours then share an edge and leave no gap, at any scale.</summary>
    private const float Grid = 64f;

    /// <summary>Number of pieces, empty ones included.</summary>
    public int PieceCount => Count * PiecesPerTile;

    /// <summary>True when the tiles touch, and the first and last one reach the ends.</summary>
    public bool IsClosed => Step == Tile;

    /// <summary>The nearest place on the grid.</summary>
    public static float Snap(float value) => MathF.Round(value * Grid) / Grid;

    /// <summary>Tiles between two places. A tile size of 0 or less means that nothing is to be drawn.</summary>
    public static SliceRun Of(BorderImageRepeat repeat, float from, float to, float tile, SliceSource source, float edgeFrom, float edgeTo)
    {
        float length = to - from;
        if (!(length > 0f) || !(source.To > source.From)) return default;
        SliceRun Closed(float first, float size, int count) => new(from, to, source, first, size, size, count, edgeFrom, edgeTo);
        if (repeat == BorderImageRepeat.Stretch || !float.IsFinite(tile)) return Closed(from, length, 1);
        if (!(tile > 0f)) return default;
        // More tiles than this are too small to be told apart, but would still cost memory.
        if (length / tile > MaxTiles) return Closed(from, length / MaxTiles, MaxTiles);
        switch (repeat)
        {
            case BorderImageRepeat.Round:
                int whole = Math.Max((int)MathF.Round(length / tile, MidpointRounding.AwayFromZero), 1);
                return Closed(from, length / whole, whole);
            case BorderImageRepeat.Space:
                int fitting = (int)MathF.Floor(length / tile + Tolerance);
                if (fitting == 0) return default;
                float gap = (length - fitting * tile) / (fitting + 1);
                if (gap < 1f / Grid) return Closed(from, length / fitting, fitting);
                return new SliceRun(from, to, source, from + gap, tile, tile + gap, fitting, edgeFrom, edgeTo);
            default:
                // The middle tile sits in the centre; the ones at the ends are cut.
                float before = (length - tile) * 0.5f;
                int perSide = Math.Max((int)MathF.Ceiling(before / tile - Tolerance), 0);
                return Closed(from + before - perSide * tile, tile, perSide * 2 + 1);
        }
    }

    /// <summary>Part of a tile that is taken for a rounding error.</summary>
    private const float Tolerance = 1e-3f;

    /// <summary>Gives one piece; false when nothing of it is to be seen.</summary>
    public bool TryGetPiece(int index, out SlicePiece piece)
    {
        int part = index % PiecesPerTile;
        float start = First + index / PiecesPerTile * Step;
        float size = Source.To - Source.From;
        float half = MathF.Min(Source.Texel, size) * 0.5f;
        float first = start + Tile * half / size, last = start + Tile * (1f - half / size);
        float u0 = Source.From + half, u1 = Source.To - half;
        // The end of a closed tile is written as the start of the next one, so that both round to the same place.
        float end = IsClosed ? First + (index / PiecesPerTile + 1) * Step : start + Tile;
        var (a, b) = part switch { 0 => (start, first), 1 => (first, last), _ => (last, end) };
        float from = Place(a), to = Place(b);
        bool isInner = part == 1 && b > a;
        float At(float place) => isInner ? u0 + Math.Clamp((place - a) / (b - a), 0f, 1f) * (u1 - u0) : part == 2 ? u1 : u0;
        var (edgeFrom, edgeTo) = IsClosed ? (EdgeFrom, EdgeTo) : (Place(start), Place(end));
        piece = new SlicePiece(from, to, At(from), At(to), edgeFrom, edgeTo);
        return to > from;
    }

    /// <summary>A place on the grid inside the run; next to an end it is that end.</summary>
    private float Place(float value)
    {
        float snapped = Snap(value);
        if (snapped <= From + 1f / Grid) return From;
        return snapped >= To - 1f / Grid ? To : snapped;
    }
}
