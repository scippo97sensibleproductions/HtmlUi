#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>
/// Ear clipping of a simple polygon (convex or concave) into triangles, so a clip-path polygon
/// can cut shapes on the CPU one convex triangle at a time. Degenerate input (fewer than three
/// points, or a zero-area outline) yields no triangles, which clips everything away.
/// </summary>
internal static class PolygonTriangulation
{
    /// <summary>
    /// Triangulates the polygon given by <paramref name="points"/> (border-box coordinates) into
    /// index triples over the same points. The result is appended to <paramref name="output"/>.
    /// </summary>
    public static void Triangulate(ReadOnlySpan<(float X, float Y)> points, List<int> output)
    {
        output.Clear();
        int count = points.Length;
        if (count < 3) return;
        float winding = SignedArea(points);
        if (winding == 0f) return;
        var remaining = new List<int>(count);
        for (int i = 0; i < count; i++) remaining.Add(i);
        DropCollinear(points, remaining);
        if (remaining.Count < 3) return;
        int guard = remaining.Count * remaining.Count + 1;
        while (remaining.Count > 3 && guard-- > 0)
        {
            bool clipped = false;
            for (int i = 0; i < remaining.Count; i++)
            {
                int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int curr = remaining[i];
                int next = remaining[(i + 1) % remaining.Count];
                if (!IsEar(points, remaining, prev, curr, next, winding)) continue;
                output.Add(prev);
                output.Add(curr);
                output.Add(next);
                remaining.RemoveAt(i);
                clipped = true;
                break;
            }
            if (!clipped) break;
        }
        if (remaining.Count == 3 && guard > 0 && SignedArea(points, remaining[0], remaining[1], remaining[2]) != 0f)
        {
            output.Add(remaining[0]);
            output.Add(remaining[1]);
            output.Add(remaining[2]);
        }
    }

    /// <summary>Removes duplicate closing points and collinear vertices, which must not stall ear clipping.</summary>
    private static void DropCollinear(ReadOnlySpan<(float X, float Y)> points, List<int> remaining)
    {
        bool changed = true;
        while (changed && remaining.Count > 3)
        {
            changed = false;
            for (int i = remaining.Count - 1; i >= 0; i--)
            {
                int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int curr = remaining[i];
                int next = remaining[(i + 1) % remaining.Count];
                var p = points[prev];
                var c = points[curr];
                var n = points[next];
                bool duplicate = c.X == n.X && c.Y == n.Y;
                float area = (c.X - p.X) * (n.Y - p.Y) - (c.Y - p.Y) * (n.X - p.X);
                if (duplicate || area == 0f)
                {
                    remaining.RemoveAt(i);
                    changed = true;
                }
            }
        }
    }

    /// <summary>Signed double area of the whole polygon; zero for a degenerate outline. Computed once per ear test.</summary>
    private static float SignedArea(ReadOnlySpan<(float X, float Y)> points)
    {
        float area = 0f;
        for (int i = 0; i < points.Length; i++)
        {
            var (x1, y1) = points[i];
            var (x2, y2) = points[(i + 1) % points.Length];
            area += x1 * y2 - x2 * y1;
        }
        return area;
    }

    /// <summary>Signed double area of one triangle.</summary>
    private static float SignedArea(ReadOnlySpan<(float X, float Y)> points, int a, int b, int c)
    {
        var (ax, ay) = points[a];
        var (bx, by) = points[b];
        var (cx, cy) = points[c];
        return (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
    }

    /// <summary>
    /// True when the vertex is a convex ear of the remaining polygon: its triangle contains no
    /// other remaining vertex. Collinear (zero-area) ears are skipped so flat slivers never
    /// stall the clipping and a duplicate closing point cannot eat a real triangle.
    /// </summary>
    private static bool IsEar(ReadOnlySpan<(float X, float Y)> points, List<int> remaining, int prev, int curr, int next, float winding)
    {
        var area = SignedArea(points, prev, curr, next);
        if (area == 0f) return false;
        if (winding != 0f && Math.Sign(area) != Math.Sign(winding)) return false;
        foreach (int other in remaining)
        {
            if (other == prev || other == curr || other == next) continue;
            if (PointInTriangle(points[other], points[prev], points[curr], points[next])) return false;
        }
        return true;
    }

    /// <summary>Inclusive point-in-triangle test via barycentric signs.</summary>
    private static bool PointInTriangle((float X, float Y) p, (float X, float Y) a, (float X, float Y) b, (float X, float Y) c)
    {
        float d1 = Cross(a, b, p);
        float d2 = Cross(b, c, p);
        float d3 = Cross(c, a, p);
        bool negative = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool positive = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
        return !(negative && positive);
    }

    /// <summary>Cross product of (b - a) and (p - a).</summary>
    private static float Cross((float X, float Y) a, (float X, float Y) b, (float X, float Y) p)
        => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
}
