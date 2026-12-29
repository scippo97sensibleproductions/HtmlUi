#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>An upright rectangle in device px, given by its edges.</summary>
internal readonly record struct DeviceRect(float Left, float Top, float Right, float Bottom)
{
    /// <summary>Two shapes that only touch do not overlap, also after rounding errors.</summary>
    private const float Touching = 0.05f;

    /// <summary>Contains nothing; a union with it changes nothing.</summary>
    public static DeviceRect Empty => new(float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NegativeInfinity);

    /// <summary>True without any area.</summary>
    public bool IsEmpty => !(Right > Left && Bottom > Top);

    public DeviceRect Union(in DeviceRect other)
        => new(Math.Min(Left, other.Left), Math.Min(Top, other.Top), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

    public DeviceRect Intersect(in DeviceRect other)
        => new(Math.Max(Left, other.Left), Math.Max(Top, other.Top), Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));

    /// <summary>The same size at another place.</summary>
    public DeviceRect Moved(float x, float y) => new(Left + x, Top + y, Right + x, Bottom + y);

    /// <summary>True when both share more than an edge.</summary>
    public bool Overlaps(in DeviceRect other)
        => Left + Touching < other.Right && other.Left + Touching < Right && Top + Touching < other.Bottom && other.Top + Touching < Bottom;

    /// <summary>True when the other rectangle lies inside.</summary>
    public bool Contains(in DeviceRect other)
        => other.Left >= Left && other.Top >= Top && other.Right <= Right && other.Bottom <= Bottom;

    /// <summary>The smallest one around points.</summary>
    public static DeviceRect Around(List<Vector2> points)
    {
        var rect = Empty;
        foreach (var p in points) rect = rect.Union(new DeviceRect(p.X, p.Y, p.X, p.Y));
        return rect;
    }

    /// <summary>The smallest one around a local rectangle after its transform.</summary>
    public static DeviceRect Around(float left, float top, float right, float bottom, in Affine2D world, float scale)
    {
        var (x0, y0) = world.TransformPoint(left, top);
        var (x1, y1) = world.TransformPoint(right, top);
        var (x2, y2) = world.TransformPoint(right, bottom);
        var (x3, y3) = world.TransformPoint(left, bottom);
        return new DeviceRect(
            Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)) * scale, Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)) * scale,
            Math.Max(Math.Max(x0, x1), Math.Max(x2, x3)) * scale, Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)) * scale);
    }
}
