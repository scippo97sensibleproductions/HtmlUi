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
}
