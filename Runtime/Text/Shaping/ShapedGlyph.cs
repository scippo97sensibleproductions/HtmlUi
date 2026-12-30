#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>One shaped glyph with its pen position in CSS px relative to the fragment origin.</summary>
public readonly struct ShapedGlyph : IEquatable<ShapedGlyph>
{
    /// <summary>Face the glyph came from.</summary>
    public FontFace Face { get; }

    /// <summary>Glyph index within the face.</summary>
    public int Glyph { get; }

    /// <summary>Pen x in CSS px.</summary>
    public float X { get; }

    /// <summary>Advance width in CSS px.</summary>
    public float Advance { get; }

    /// <summary>Source cluster index.</summary>
    public int Cluster { get; }

    /// <summary>Builds one shaped glyph.</summary>
    public ShapedGlyph(FontFace face, int glyph, float x, float advance, int cluster)
    {
        Face = face;
        Glyph = glyph;
        X = x;
        Advance = advance;
        Cluster = cluster;
    }

    /// <summary>Field-wise equality.</summary>
    public bool Equals(ShapedGlyph other) => ReferenceEquals(Face, other.Face) && Glyph == other.Glyph && X.Equals(other.X) && Advance.Equals(other.Advance) && Cluster == other.Cluster;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is ShapedGlyph other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(Face, Glyph, X, Advance, Cluster);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(ShapedGlyph left, ShapedGlyph right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(ShapedGlyph left, ShapedGlyph right) => !left.Equals(right);
}
