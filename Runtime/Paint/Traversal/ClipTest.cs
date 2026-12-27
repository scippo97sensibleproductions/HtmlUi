#nullable enable
using HtmlUi.Css;
using System;

namespace HtmlUi.Paint;

/// <summary>
/// Point-in-clips test over a paint sequence. A point is inside when it is inside the step's
/// overflow clip chain and every clip-path chain reachable through Parent indices.
/// </summary>
internal static class ClipTest
{
    /// <summary>
    /// True when the CSS point lies inside both the overflow chain starting at clip and the
    /// clip-path chain starting at polygonClip (the step's own polygon head, which for an
    /// escaped positioned box differs from its overflow chain's head).
    /// </summary>
    public static bool Contains(PaintSequence sequence, int clip, int polygonClip, float cssX, float cssY)
        => ContainsChain(sequence, clip, cssX, cssY) && ContainsChain(sequence, polygonClip, cssX, cssY);

    /// <summary>Walks one chain from its head inside-testing every node.</summary>
    private static bool ContainsChain(PaintSequence sequence, int clip, float cssX, float cssY)
    {
        var clips = sequence.Clips;
        while (clip >= 0)
        {
            if (clip >= clips.Count) return false;
            var node = clips[clip];
            if (node.IsRect)
            {
                if (!Inside(node.Rect, node.Inverse, cssX, cssY)) return false;
            }
            else if (!InsidePolygon(node.Polygon, node.Inverse, cssX, cssY)) return false;
            clip = node.Parent;
        }
        return true;
    }



    /// <summary>Point in a clip-path polygon, tested in the clip box's border-box space (ray casting).</summary>
    private static bool InsidePolygon((float X, float Y)[] polygon, in Affine2D inverse, float cssX, float cssY)
    {
        if (polygon.Length < 3) return false;
        var (x, y) = inverse.TransformPoint(cssX, cssY);
        if (!float.IsFinite(x) || !float.IsFinite(y)) return false;
        return PointInPolygon(polygon, x, y);
    }

    /// <summary>Even-odd point-in-polygon test; points on an edge count as inside.</summary>
    private static bool PointInPolygon((float X, float Y)[] polygon, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            var (xi, yi) = polygon[i];
            var (xj, yj) = polygon[j];
            if (OnSegment(xi, yi, xj, yj, x, y)) return true;
            if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
        }
        return inside;
    }

    /// <summary>True when the point lies on the segment (inclusive).</summary>
    private static bool OnSegment(float ax, float ay, float bx, float by, float x, float y)
    {
        float cross = (x - ax) * (by - ay) - (y - ay) * (bx - ax);
        if (cross != 0f) return false;
        return x >= Math.Min(ax, bx) && x <= Math.Max(ax, bx) && y >= Math.Min(ay, by) && y <= Math.Max(ay, by);
    }

    /// <summary>Point in one rounded rect, tested in clip-local space via the signed distance.</summary>
    private static bool Inside(in ClipRect rect, in Affine2D inverse, float cssX, float cssY)
    {
        var (lx, ly) = inverse.TransformPoint(cssX, cssY);
        if (!float.IsFinite(lx) || !float.IsFinite(ly)) return false;
        float hx = rect.W * 0.5f;
        float hy = rect.H * 0.5f;
        if (hx <= 0f || hy <= 0f) return false;
        float rx = lx - (rect.X + hx);
        float ry = ly - (rect.Y + hy);
        var radii = rect.Radii;
        float radius = rx < 0f ? (ry < 0f ? radii.TopLeft : radii.BottomLeft) : ry < 0f ? radii.TopRight : radii.BottomRight;
        if (radius <= 0f) return MathF.Abs(rx) <= hx && MathF.Abs(ry) <= hy;
        return SdRoundRect(rx, ry, hx, hy, radius) <= 0f;
    }

    /// <summary>Signed distance to a rounded rect (negative inside); the radius is clamped to the half size.</summary>
    private static float SdRoundRect(float lx, float ly, float hx, float hy, float radius)
    {
        float limit = Math.Max(0f, Math.Min(hx, hy));
        float r = Math.Clamp(radius, 0f, limit);
        float qx = MathF.Abs(lx) - (hx - r);
        float qy = MathF.Abs(ly) - (hy - r);
        float ox = Math.Max(qx, 0f);
        float oy = Math.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
    }
}
