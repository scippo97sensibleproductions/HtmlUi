#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>One outline point in em space (y up).</summary>
public readonly struct GlyphPoint : IEquatable<GlyphPoint>
{
    /// <summary>Em-space x.</summary>
    public float X { get; }

    /// <summary>Em-space y.</summary>
    public float Y { get; }

    /// <summary>True when the point is on the curve.</summary>
    public bool OnCurve { get; }

    /// <summary>Builds one outline point.</summary>
    public GlyphPoint(float x, float y, bool onCurve)
    {
        X = x;
        Y = y;
        OnCurve = onCurve;
    }

    /// <summary>Field-wise equality.</summary>
    public bool Equals(GlyphPoint other) => X.Equals(other.X) && Y.Equals(other.Y) && OnCurve == other.OnCurve;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is GlyphPoint other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(X, Y, OnCurve);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(GlyphPoint left, GlyphPoint right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(GlyphPoint left, GlyphPoint right) => !left.Equals(right);
}
