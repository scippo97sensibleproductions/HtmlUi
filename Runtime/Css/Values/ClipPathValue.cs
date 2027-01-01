#nullable enable
using System;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>
/// The computed value of <c>clip-path</c>: <c>none</c>, a polygon as written, or a basic shape
/// (circle, ellipse, inset) that resolves to a polygon of the border box at paint time.
/// </summary>
public sealed record ClipPathValue
{
    /// <summary>The <c>none</c> value: no clipping.</summary>
    public static readonly ClipPathValue None = new([]);

    /// <summary>The polygon vertices as written; empty for <c>none</c> and for basic shapes.</summary>
    public ImmutableArray<ClipPathPoint> Points { get; init; }

    /// <summary>Basic shape kind: 0 polygon/none, 1 circle, 2 ellipse, 3 inset.</summary>
    public int ShapeKind { get; init; }

    /// <summary>Basic-shape lengths as written: circle radius; ellipse radii; inset top/right/bottom/left.</summary>
    public ImmutableArray<Length> ShapeLengths { get; init; }

    /// <summary>Circle/ellipse centre as written (default 50% 50% of the box).</summary>
    public ClipPathPoint Center { get; init; }

    /// <summary>Builds a polygon value from its points.</summary>
    public ClipPathValue(ImmutableArray<ClipPathPoint> points) => Points = points;

    /// <summary>Builds a basic-shape value from its lengths and centre.</summary>
    public ClipPathValue(int shapeKind, ImmutableArray<Length> shapeLengths, ClipPathPoint center)
    {
        ShapeKind = shapeKind;
        ShapeLengths = shapeLengths;
        Center = center;
    }

    /// <summary>True when the element is not clipped.</summary>
    public bool IsNone => ShapeKind == 0 && Points.IsDefaultOrEmpty;

    /// <summary>Resolves the shape against a border box of the given size, in border-box coordinates.</summary>
    public (float X, float Y)[] Resolve(float width, float height)
    {
        return ShapeKind switch
        {
            1 => ResolveCurve(width, height, CircleRadius(width, height), CircleRadius(width, height)),
            2 => ResolveCurve(width, height, ShapeLengths[0].Resolve(width, 0f), ShapeLengths[1].Resolve(height, 0f)),
            3 => ResolveInset(width, height),
            _ => ResolvePolygon(width, height),
        };
    }

    private (float X, float Y)[] ResolvePolygon(float width, float height)
    {
        if (IsNone) return [];
        var resolved = new (float X, float Y)[Points.Length];
        for (int i = 0; i < Points.Length; i++)
        {
            var point = Points[i];
            resolved[i] = (point.X.Resolve(width, 0f), point.Y.Resolve(height, 0f));
        }
        return resolved;
    }

    /// <summary>circle(r): a percentage is of the reference diagonal sqrt(w^2+h^2)/sqrt(2).</summary>
    private float CircleRadius(float width, float height)
    {
        Length r = ShapeLengths[0];
        if (r.Percent != 0f)
        {
            double diagonal = Math.Sqrt((double)width * width + (double)height * height) / Math.Sqrt(2);
            return (float)(r.Percent / 100.0 * diagonal);
        }
        return r.Resolve(width, 0f);
    }

    /// <summary>A circle or ellipse approximated by 64 points around its centre.</summary>
    private (float X, float Y)[] ResolveCurve(float width, float height, float rx, float ry)
    {
        float cx = Center.X.Kind == LengthKind.Value ? Center.X.Resolve(width, width * 0.5f) : width * 0.5f;
        float cy = Center.Y.Kind == LengthKind.Value ? Center.Y.Resolve(height, height * 0.5f) : height * 0.5f;
        const int Segments = 64;
        var points = new (float X, float Y)[Segments];
        for (int i = 0; i < Segments; i++)
        {
            double angle = i * 2.0 * Math.PI / Segments;
            points[i] = ((float)(cx + Math.Cos(angle) * rx), (float)(cy + Math.Sin(angle) * ry));
        }
        return points;
    }

    /// <summary>inset(top right bottom left): the rectangle inside those distances from each edge.</summary>
    private (float X, float Y)[] ResolveInset(float width, float height)
    {
        float top = ShapeLengths[0].Resolve(height, 0f), right = ShapeLengths[1].Resolve(width, 0f);
        float bottom = ShapeLengths[2].Resolve(height, 0f), left = ShapeLengths[3].Resolve(width, 0f);
        return [(left, top), (width - right, top), (width - right, height - bottom), (left, height - bottom)];
    }
}
