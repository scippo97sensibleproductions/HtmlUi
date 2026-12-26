#nullable enable
using HtmlUi.Css;
using System;

namespace HtmlUi.Paint;

/// <summary>
/// Point-in-clips test over a paint sequence. A point is inside when it is inside the step's clip
/// and every ancestor clip reachable through Parent.
/// </summary>
internal static class ClipTest
{
    /// <summary>True when the CSS point lies inside the clip chain starting at index clip.</summary>
    public static bool Contains(PaintSequence sequence, int clip, float cssX, float cssY)
    {
        var clips = sequence.Clips;
        while (clip >= 0)
        {
            if (clip >= clips.Count) return false;
            var node = clips[clip];
            if (!Inside(node.Rect, node.Inverse, cssX, cssY)) return false;
            clip = node.Parent;
        }
        return true;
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
