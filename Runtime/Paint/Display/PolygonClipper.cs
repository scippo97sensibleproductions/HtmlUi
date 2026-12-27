#nullable enable
using HtmlUi.Css;
using System.Collections.Generic;
using System.Numerics;

namespace HtmlUi.Paint;

/// <summary>
/// Sutherland-Hodgman cutting of one polygon against the four clip edges. Two reused buffers are
/// swapped between half-planes, so cutting allocates nothing after warm-up.
/// </summary>
internal sealed class PolygonClipper
{
    private readonly List<Vector2> first = [];
    private readonly List<Vector2> second = [];

    /// <summary>
    /// Cuts the polygon against one clip rect. Points are device px; the clip's inverse maps them
    /// to clip-local CSS px. The result is left in the first buffer, ready to fan-triangulate.
    /// </summary>
    public List<Vector2> Clip(List<Vector2> polygon, in ClipRect rect, Affine2D inverseClip, float scale)
    {
        this.first.Clear();
        this.first.AddRange(polygon);
        var first = this.first;
        var second = this.second;
        bool currentIsFirst = true;
        currentIsFirst = HalfPlane(ref first, ref second, currentIsFirst, rect.X, inverseClip, scale, true, false);
        currentIsFirst = HalfPlane(ref first, ref second, currentIsFirst, rect.X + rect.W, inverseClip, scale, true, true);
        currentIsFirst = HalfPlane(ref first, ref second, currentIsFirst, rect.Y, inverseClip, scale, false, false);
        currentIsFirst = HalfPlane(ref first, ref second, currentIsFirst, rect.Y + rect.H, inverseClip, scale, false, true);
        if (!currentIsFirst)
        {
            this.first.Clear();
            this.first.AddRange(this.second);
        }
        return this.first;
    }

    private static bool HalfPlane(ref List<Vector2> first, ref List<Vector2> second, bool currentIsFirst,
        float bound, Affine2D inverseClip, float scale, bool xAxis, bool upper)
    {
        var input = currentIsFirst ? first : second;
        var output = currentIsFirst ? second : first;
        output.Clear();
        if (input.Count == 0) return !currentIsFirst;
        var prev = input[input.Count - 1];
        float dPrev = Distance(prev, xAxis, bound, upper, inverseClip, scale);
        bool inPrev = dPrev >= 0f;
        for (int i = 0; i < input.Count; i++)
        {
            var cur = input[i];
            float dCur = Distance(cur, xAxis, bound, upper, inverseClip, scale);
            bool inCur = dCur >= 0f;
            if (inCur != inPrev)
            {
                float t = dPrev / (dPrev - dCur);
                output.Add(new Vector2(prev.X + (cur.X - prev.X) * t, prev.Y + (cur.Y - prev.Y) * t));
            }
            if (inCur) output.Add(cur);
            prev = cur;
            dPrev = dCur;
            inPrev = inCur;
        }
        return !currentIsFirst;
    }

    /// <summary>Signed distance of a device point from one clip edge, in clip-local units.</summary>
    private static float Distance(Vector2 p, bool xAxis, float bound, bool upper, Affine2D inverseClip, float scale)
    {
        var (lx, ly) = inverseClip.TransformPoint(p.X / scale, p.Y / scale);
        float coordinate = xAxis ? lx : ly;
        return upper ? bound - coordinate : coordinate - bound;
    }

    /// <summary>
    /// Cuts the polygon, given in device px, against one convex triangle of a clip-path polygon.
    /// The triangle is in the clip box's local (border-box) coordinates; the clip inverse maps
    /// device points back into them. Winding decides which side of each edge is inside, so the
    /// triangle may be given in either order. The result is left in the first buffer.
    /// </summary>
    public List<Vector2> ClipTriangle(List<Vector2> polygon, (float X, float Y) a, (float X, float Y) b, (float X, float Y) c,
        Affine2D inverseClip, float scale)
    {
        this.first.Clear();
        this.first.AddRange(polygon);
        var first = this.first;
        var second = this.second;
        bool currentIsFirst = true;
        currentIsFirst = TriangleHalfPlane(ref first, ref second, currentIsFirst, a, b, c, inverseClip, scale, 0);
        currentIsFirst = TriangleHalfPlane(ref first, ref second, currentIsFirst, b, c, a, inverseClip, scale, 1);
        currentIsFirst = TriangleHalfPlane(ref first, ref second, currentIsFirst, c, a, b, inverseClip, scale, 2);
        if (!currentIsFirst)
        {
            this.first.Clear();
            this.first.AddRange(this.second);
        }
        return this.first;
    }

    /// <summary>Cuts against the half-plane of one triangle edge (edge order 0/1/2 picks the opposite vertex).</summary>
    private static bool TriangleHalfPlane(ref List<Vector2> first, ref List<Vector2> second, bool currentIsFirst,
        (float X, float Y) from, (float X, float Y) to, (float X, float Y) opposite, Affine2D inverseClip, float scale, int edge)
    {
        var input = currentIsFirst ? first : second;
        var output = currentIsFirst ? second : first;
        output.Clear();
        if (input.Count == 0) return !currentIsFirst;
        float ex = to.X - from.X, ey = to.Y - from.Y;
        float sign = ex * (opposite.Y - from.Y) - ey * (opposite.X - from.X);
        if (sign == 0f || !float.IsFinite(sign)) return !currentIsFirst;
        var prev = input[input.Count - 1];
        float dPrev = TriangleDistance(prev, from, ex, ey, inverseClip, scale, sign);
        bool inPrev = dPrev >= 0f;
        for (int i = 0; i < input.Count; i++)
        {
            var cur = input[i];
            float dCur = TriangleDistance(cur, from, ex, ey, inverseClip, scale, sign);
            bool inCur = dCur >= 0f;
            if (inCur != inPrev && dPrev != dCur)
            {
                float t = dPrev / (dPrev - dCur);
                output.Add(new Vector2(prev.X + (cur.X - prev.X) * t, prev.Y + (cur.Y - prev.Y) * t));
            }
            if (inCur) output.Add(cur);
            prev = cur;
            dPrev = dCur;
            inPrev = inCur;
        }
        return !currentIsFirst;
    }

    /// <summary>Signed, winding-normalised distance of a device point from one triangle edge, in clip-local units.</summary>
    private static float TriangleDistance(Vector2 p, (float X, float Y) from, float ex, float ey, Affine2D inverseClip, float scale, float sign)
    {
        var (lx, ly) = inverseClip.TransformPoint(p.X / scale, p.Y / scale);
        float cross = ex * (ly - from.Y) - ey * (lx - from.X);
        return cross * (sign > 0f ? 1f : -1f);
    }
}
