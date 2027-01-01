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

        bool etl0 = flip ? !tl1 : tl1;
        bool etl1 = flip ? !tl2 : tl2;
        bool etl2 = flip ? !tl0 : tl0;
        // Edge functions are linear in x: stepping by -dy across a row replaces three recomputations per pixel.
        // Each row starts from the exact formula, so rounding cannot drift beyond one row.
        double step0 = flip ? dy2 - dy1 : dy1 - dy2;
        double step1 = flip ? dy0 - dy2 : dy2 - dy0;
        double step2 = flip ? dy1 - dy0 : dy0 - dy1;

        var interp = v0; // Everything that does not vary; the loop replaces the rest.
        for (int py = py0; py <= py1; py++)
        {
            double cy = py + 0.5;
            double w0 = EdgeFunc(dx1, dy1, dx2, dy2, px0 + 0.5, cy);
            double w1 = EdgeFunc(dx2, dy2, dx0, dy0, px0 + 0.5, cy);
            double w2 = EdgeFunc(dx0, dy0, dx1, dy1, px0 + 0.5, cy);
            if (flip) { w0 = -w0; w1 = -w1; w2 = -w2; }
            for (int px = px0; px <= px1; px++, w0 += step0, w1 += step1, w2 += step2)
            {
                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                if ((w0 == 0 && !etl0) || (w1 == 0 && !etl1) || (w2 == 0 && !etl2)) continue;
                float b0 = (float)(w0 * invArea), b1 = (float)(w1 * invArea), b2 = (float)(w2 * invArea);

                interp.LX = b0 * v0.LX + b1 * v1.LX + b2 * v2.LX;
                interp.LY = b0 * v0.LY + b1 * v1.LY + b2 * v2.LY;
                interp.U = b0 * v0.U + b1 * v1.U + b2 * v2.U;
                interp.V = b0 * v0.V + b1 * v1.V + b2 * v2.V;
                interp.CX = b0 * v0.CX + b1 * v1.CX + b2 * v2.CX;
                interp.CY = b0 * v0.CY + b1 * v1.CY + b2 * v2.CY;
                interp.RTL = b0 * v0.RTL + b1 * v1.RTL + b2 * v2.RTL;
                interp.RTR = b0 * v0.RTR + b1 * v1.RTR + b2 * v2.RTR;
                interp.RBR = b0 * v0.RBR + b1 * v1.RBR + b2 * v2.RBR;
                interp.RBL = b0 * v0.RBL + b1 * v1.RBL + b2 * v2.RBL;
                interp.BT = b0 * v0.BT + b1 * v1.BT + b2 * v2.BT;
                interp.BR = b0 * v0.BR + b1 * v1.BR + b2 * v2.BR;
                interp.BB = b0 * v0.BB + b1 * v1.BB + b2 * v2.BB;
                interp.BL = b0 * v0.BL + b1 * v1.BL + b2 * v2.BL;
                interp.CRTL = b0 * v0.CRTL + b1 * v1.CRTL + b2 * v2.CRTL;
                interp.CRTR = b0 * v0.CRTR + b1 * v1.CRTR + b2 * v2.CRTR;
                interp.CRBR = b0 * v0.CRBR + b1 * v1.CRBR + b2 * v2.CRBR;
                interp.CRBL = b0 * v0.CRBL + b1 * v1.CRBL + b2 * v2.CRBL;
                interp.AX = b0 * v0.AX + b1 * v1.AX + b2 * v2.AX;
                interp.AY = b0 * v0.AY + b1 * v1.AY + b2 * v2.AY;
                interp.Blur = b0 * v0.Blur + b1 * v1.Blur + b2 * v2.Blur;

                Color4 texel = new Color4(0f, 0f, 0f, 0f);
                if (needsTexture && tex.IsValid)
                    texel = TextureSampler.Sample(tex, interp.U, interp.V);

                if (needsLayer && layer != null)
                    texel = interp.Blur > 0f
                        ? BlurredLoad(layer, px + layerX, py + layerY, (int)MathF.Ceiling(interp.Blur))
                        : layer.Load(px + layerX, py + layerY);

                PixelShader.Shade(interp, texel, out float sr, out float sg, out float sb, out float sa);
                if (sa <= 0f) continue;
                frame.Blend(px, py, sr, sg, sb, sa);
            }
        }
    }

    /// <summary>A box-blurred sample of a layer (two passes of the kernel are approximated by one wide box).</summary>
    private static Color4 BlurredLoad(FrameBuffer layer, int x, int y, int radius)
    {
        if (radius <= 0) return layer.Load(x, y);
        float r = 0f, g = 0f, b = 0f, a = 0f;
        int count = 0;
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                Color4 c = layer.Load(x + dx, y + dy);
                r += c.R; g += c.G; b += c.B; a += c.A;
                count++;
            }
        if (count == 0) return layer.Load(x, y);
        return new Color4(r / count, g / count, b / count, a / count);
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
