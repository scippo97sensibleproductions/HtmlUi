#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Paint;

namespace HtmlUi.Raster;

/// <summary>Coverage tests and interpolation for one triangle; only LX, LY, U, V, CX, CY vary across the triangle, as in the GPU shader.</summary>
internal static class TriangleRasterizer
{
    public static void Draw(in PaintVertex v0, in PaintVertex v1, in PaintVertex v2, in RasterTexture tex,
        FrameBuffer? layer, FrameBuffer frame, int bandY0, int bandY1)
    {
        double dx0 = v0.X, dy0 = v0.Y, dx1 = v1.X, dy1 = v1.Y, dx2 = v2.X, dy2 = v2.Y;
        if (!double.IsFinite(dx0) || !double.IsFinite(dy0) || !double.IsFinite(dx1) ||
            !double.IsFinite(dy1) || !double.IsFinite(dx2) || !double.IsFinite(dy2)) return;

        double minX = Math.Min(dx0, Math.Min(dx1, dx2));
        double maxX = Math.Max(dx0, Math.Max(dx1, dx2));
        double minY = Math.Min(dy0, Math.Min(dy1, dy2));
        double maxY = Math.Max(dy0, Math.Max(dy1, dy2));
        int px0 = ClampToInt(Math.Floor(minX), 0, frame.Width - 1);
        int px1 = ClampToInt(Math.Ceiling(maxX) - 1, 0, frame.Width - 1);
        int py0 = ClampToInt(Math.Floor(minY), 0, frame.Height - 1);
        int py1 = ClampToInt(Math.Ceiling(maxY) - 1, 0, frame.Height - 1);
        py0 = Math.Max(py0, bandY0);
        py1 = Math.Min(py1, bandY1 - 1);
        if (px0 > px1 || py0 > py1) return;

        double area2 = (dx1 - dx0) * (dy2 - dy0) - (dy1 - dy0) * (dx2 - dx0);
        if (area2 == 0) return;
        bool flip = area2 < 0;
        bool tl0 = IsTopLeft(dy0, dx0, dy1, dx1);
        bool tl1 = IsTopLeft(dy1, dx1, dy2, dx2);
        bool tl2 = IsTopLeft(dy2, dx2, dy0, dx0);
        double invArea = 1.0 / Math.Abs(area2);
        bool needsTexture = (int)v0.Mode == (int)PaintMode.Texture || (int)v0.Mode == (int)PaintMode.Glyph;

        bool needsLayer = (int)v0.Mode == (int)PaintMode.Layer;
        int layerX = needsLayer ? (int)MathF.Round(v0.U) : 0, layerY = needsLayer ? (int)MathF.Round(v0.V) : 0;

        var interp = v0; // Everything that does not vary; the loop replaces the rest.
        for (int py = py0; py <= py1; py++)
        {
            double cy = py + 0.5;
            for (int px = px0; px <= px1; px++)
            {
                double cx = px + 0.5;
                double w0 = EdgeFunc(dx1, dy1, dx2, dy2, cx, cy);
                double w1 = EdgeFunc(dx2, dy2, dx0, dy0, cx, cy);
                double w2 = EdgeFunc(dx0, dy0, dx1, dy1, cx, cy);
                if (flip) { w0 = -w0; w1 = -w1; w2 = -w2; }
                bool etl0 = flip ? !tl1 : tl1;
                bool etl1 = flip ? !tl2 : tl2;
                bool etl2 = flip ? !tl0 : tl0;
                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                if ((w0 == 0 && !etl0) || (w1 == 0 && !etl1) || (w2 == 0 && !etl2)) continue;
                float b0 = (float)(w0 * invArea), b1 = (float)(w1 * invArea), b2 = (float)(w2 * invArea);

                interp.LX = b0 * v0.LX + b1 * v1.LX + b2 * v2.LX;
                interp.LY = b0 * v0.LY + b1 * v1.LY + b2 * v2.LY;
                interp.U = b0 * v0.U + b1 * v1.U + b2 * v2.U;
                interp.V = b0 * v0.V + b1 * v1.V + b2 * v2.V;
                interp.CX = b0 * v0.CX + b1 * v1.CX + b2 * v2.CX;
                interp.CY = b0 * v0.CY + b1 * v1.CY + b2 * v2.CY;

                Color4 texel = new Color4(0f, 0f, 0f, 0f);
                if (needsTexture && tex.IsValid)
                    texel = TextureSampler.Sample(tex, interp.U, interp.V);

                if (needsLayer && layer != null) texel = layer.Load(px + layerX, py + layerY);

                PixelShader.Shade(interp, texel, out float sr, out float sg, out float sb, out float sa);
                if (sa <= 0f) continue;
                frame.Blend(px, py, sr, sg, sb, sa);
            }
        }
    }

    /// <summary>Clamps a double coordinate into an int range.</summary>
    private static int ClampToInt(double v, int min, int max)
    {
        if (v < min) return min;
        if (v > max) return max;
        return (int)v;
    }

    /// <summary>Top-left fill rule: shared edges are drawn exactly once.</summary>
    private static bool IsTopLeft(double ay, double ax, double by, double bx)
    {
        if (ay == by) return bx > ax;
        return by < ay;
    }

    /// <summary>Edge function (twice the signed area of the edge/point triangle).</summary>
    private static double EdgeFunc(double ax, double ay, double bx, double by, double px, double py)
    {
        return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
    }
}
