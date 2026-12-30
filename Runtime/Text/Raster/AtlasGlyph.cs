#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Where a rasterised glyph landed in the atlas, in texels.</summary>
public readonly struct AtlasGlyph : IEquatable<AtlasGlyph>
{
    /// <summary>Atlas page index.</summary>
    public int Page { get; }

    /// <summary>Left texel of the glyph rect on its page.</summary>
    public int X { get; }

    /// <summary>Top texel of the glyph rect on its page.</summary>
    public int Y { get; }

    /// <summary>Glyph rect width in texels.</summary>
    public int Width { get; }

    /// <summary>Glyph rect height in texels.</summary>
    public int Height { get; }

    /// <summary>Bearing: texels from the pen to the left edge.</summary>
    public int Left { get; }

    /// <summary>Offset from the baseline up to the top edge.</summary>
    public int Top { get; }

    /// <summary>Builds a placed glyph record.</summary>
    public AtlasGlyph(int page, int x, int y, int width, int height, int left, int top)
    {
        Page = page; X = x; Y = y; Width = width; Height = height; Left = left; Top = top;
    }

    /// <summary>Field-wise equality.</summary>
    public bool Equals(AtlasGlyph other)
        => Page == other.Page && X == other.X && Y == other.Y && Width == other.Width && Height == other.Height && Left == other.Left && Top == other.Top;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is AtlasGlyph other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(Page, X, Y, Width, Height, Left, Top);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(AtlasGlyph left, AtlasGlyph right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(AtlasGlyph left, AtlasGlyph right) => !left.Equals(right);
}
