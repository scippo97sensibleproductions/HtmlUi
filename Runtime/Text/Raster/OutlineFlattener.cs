#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Flattens quadratics adaptively to a tenth of a pixel, inserting implied on-curve midpoints.</summary>
internal static class OutlineFlattener
{
    private const float Tolerance = 0.1f;

    /// <summary>Sends every contour edge of an outline to the sink in device space.</summary>
    public static void Flatten<TSink>(IReadOnlyList<IReadOnlyList<GlyphPoint>> contours, float scale, float offsetX, float originY, TSink sink)
        where TSink : struct, IEdgeSink
    {
        if (contours is null) return;
        foreach (var contour in contours)
        {
            if (contour is null || contour.Count == 0) continue;
            FlattenContour(contour, scale, offsetX, originY, ref sink);
        }
    }

    /// <summary>Walks one contour, resolving a leading off-curve run before emitting segments.</summary>
    private static void FlattenContour<TSink>(IReadOnlyList<GlyphPoint> pts, float scale, float offsetX, float originY, ref TSink sink)
        where TSink : struct, IEdgeSink
    {
        int n = pts.Count;
        if (n == 0) return;

        float startEx, startEy;
        int idx;
        if (!pts[0].OnCurve && !pts[n - 1].OnCurve)
        {
            startEx = (pts[0].X + pts[n - 1].X) * 0.5f;
            startEy = (pts[0].Y + pts[n - 1].Y) * 0.5f;
            idx = 0;
        }
        else if (!pts[0].OnCurve)
        {
            startEx = pts[n - 1].X;
            startEy = pts[n - 1].Y;
            idx = 0;
        }
        else
        {
            startEx = pts[0].X;
            startEy = pts[0].Y;
            idx = 1;
        }

        Dev(startEx, startEy, scale, offsetX, originY, out float curX, out float curY);
        float startX = curX;
        float startY = curY;
        if (n == 1) return;

        bool havePending = false;
        float pendX = 0f, pendY = 0f;

        for (int i = idx; i < n; i++)
        {
            GlyphPoint p = pts[i];
            Dev(p.X, p.Y, scale, offsetX, originY, out float dx, out float dy);
            if (p.OnCurve)
            {
                if (havePending)
                {
                    FlattenQuad(curX, curY, pendX, pendY, dx, dy, ref sink);
                    havePending = false;
                }
                else
                {
                    sink.Edge(curX, curY, dx, dy);
                }
                curX = dx;
                curY = dy;
            }
            else
            {
                if (havePending)
                {
                    float mx = (pendX + dx) * 0.5f;
                    float my = (pendY + dy) * 0.5f;
                    FlattenQuad(curX, curY, pendX, pendY, mx, my, ref sink);
                    curX = mx;
                    curY = my;
                }
                pendX = dx;
                pendY = dy;
                havePending = true;
            }
        }

        if (havePending)
            FlattenQuad(curX, curY, pendX, pendY, startX, startY, ref sink);
        else
            sink.Edge(curX, curY, startX, startY);
    }

    /// <summary>Adaptively subdivides a quadratic until its control point is within tolerance of the chord midpoint.</summary>
    private static void FlattenQuad<TSink>(float x0, float y0, float cx, float cy, float x1, float y1, ref TSink sink)
        where TSink : struct, IEdgeSink
    {
        Span<float> stack = stackalloc float[96];
        int sp = 0;
        stack[sp++] = x0; stack[sp++] = y0; stack[sp++] = cx; stack[sp++] = cy; stack[sp++] = x1; stack[sp++] = y1;
        int guard = 0;
        while (sp >= 6 && guard++ < 8192)
        {
            float ax = stack[sp - 6], ay = stack[sp - 5];
            float bx = stack[sp - 4], by = stack[sp - 3];
            float ex = stack[sp - 2], ey = stack[sp - 1];
            sp -= 6;

            float mx = (ax + 2f * bx + ex) * 0.25f;
            float my = (ay + 2f * by + ey) * 0.25f;
            float ddx = bx - mx;
            float ddy = by - my;

            if (ddx * ddx + ddy * ddy <= Tolerance * Tolerance || sp > 80)
            {
                sink.Edge(ax, ay, ex, ey);
                continue;
            }

            float abx = (ax + bx) * 0.5f, aby = (ay + by) * 0.5f;
            float bcx = (bx + ex) * 0.5f, bcy = (by + ey) * 0.5f;
            stack[sp++] = mx; stack[sp++] = my; stack[sp++] = bcx; stack[sp++] = bcy; stack[sp++] = ex; stack[sp++] = ey;
            stack[sp++] = ax; stack[sp++] = ay; stack[sp++] = abx; stack[sp++] = aby; stack[sp++] = mx; stack[sp++] = my;
        }
    }

    /// <summary>Maps an em point (y up) to device space (y down).</summary>
    private static void Dev(float ex, float ey, float scale, float offsetX, float originY, out float dx, out float dy)
    {
        dx = ex * scale + offsetX;
        dy = originY - ey * scale;
    }
}
