#nullable enable
using System;
using System.Threading.Tasks;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>Software rasteriser that paints one gradient (optionally masked) into a device-size RGBA bitmap.</summary>
internal static class GradientBaker
{
    private const int MaxSide = 4096;
    private const int ParallelThreshold = 256;

    /// <summary>
    /// Renders the request. Sizes are already device px; scale converts CSS px inside the gradients.
    /// Axis-aligned non-repeating linear gradients return a 1 px strip on the constant axis.
    /// </summary>
    public static BakedTexture Bake(int id, BakeRequest r)
    {
        float devW = Math.Max(r.Width, 0f);
        float devH = Math.Max(r.Height, 0f);
        var image = r.Image ?? new LinearGradient();
        var eval = GradientEvaluator.Create(image, r.Tile?.Width ?? devW, r.Tile?.Height ?? devH, r.Scale);
        var maskEval = r.Mask is { } mask ? GradientEvaluator.Create(mask, devW, devH, r.Scale) : null;
        bool isStrip = r.Mask == null && r.Tile == null && !image.Repeating;
        (int texW, int texH) = TextureSize(isStrip ? eval.Sampler.OnlyAxis : null, devW, devH);
        var rgba = new byte[texW * texH * 4];
        Fill(rgba, texW, texH, eval, r.Tile, maskEval, devW, devH);
        return new BakedTexture { Id = id, Width = texW, Height = texH, Rgba = rgba, Repeat = r.Repeat };
    }

    /// <summary>Where colours change along one axis only, one px of the other is enough.</summary>
    private static (int W, int H) TextureSize(GradientAxis? onlyAxis, float devW, float devH)
        => (onlyAxis == GradientAxis.Vertical ? 1 : ClampToMax(CeilToAtLeastOne(devW)), onlyAxis == GradientAxis.Horizontal ? 1 : ClampToMax(CeilToAtLeastOne(devH)));

    /// <summary>Fills the bitmap row by row, supersampling near hard edges; parallel above the size threshold.</summary>
    private static void Fill(byte[] rgba, int texW, int texH, GradientEvaluator eval, GradientTile? tile, GradientEvaluator? maskEval, float devW, float devH)
    {
        float stepX = devW / texW;
        float stepY = devH / texH;

        void FillRow(int y)
        {
            float py = (y + 0.5f) * stepY;
            int row = y * texW * 4;
            float rowT = float.NaN;
            float dtDx = 0f;
            if (tile == null && eval.Sampler is LinearSampler ls && ls.Length > 0f)
            {
                rowT = ls.RowStart(py) + 0.5f * stepX * ls.StepPerPixelX;
                dtDx = stepX * ls.StepPerPixelX;
            }

            for (int x = 0; x < texW; x++)
            {
                float px = (x + 0.5f) * stepX;
                int o = row + x * 4;
                float ix = px, iy = py;
                if (tile?.TryFold(ref ix, ref iy) == false) continue;
                float t = dtDx != 0f ? rowT + x * dtDx : eval.Sample(ix, iy);
                float mt = maskEval?.Sample(px, py) ?? float.NaN;

                if (eval.IsNearHardEdge(t, ix, iy) || (maskEval != null && maskEval.IsNearHardEdge(mt, px, py)))
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float qx = px + ((sx + 0.5f) / 4f - 0.5f) * stepX;
                        float qy = py + ((sy + 0.5f) / 4f - 0.5f) * stepY;
                        var c = SampleAt(eval, tile, maskEval, qx, qy);
                        r += c.R; g += c.G; b += c.B; a += c.A;
                    }
                    WritePixel(rgba, o, r / 16f, g / 16f, b / 16f, a / 16f);
                }
                else
                {
                    var c = eval.Evaluate(t);
                    if (maskEval != null)
                    {
                        var mc = maskEval.Evaluate(mt);
                        c = (c.R * mc.A, c.G * mc.A, c.B * mc.A, c.A * mc.A);
                    }
                    WritePixel(rgba, o, c.R, c.G, c.B, c.A);
                }
            }
        }

        // The web has a single thread, where waiting for others would hang.
        if (Environment.ProcessorCount > 1 && (long)texW * texH > (long)ParallelThreshold * ParallelThreshold)
            Parallel.For(0, texH, FillRow);
        else
            for (int y = 0; y < texH; y++) FillRow(y);
    }

    /// <summary>Premultiplied colour at one device point, mask applied.</summary>
    private static (float R, float G, float B, float A) SampleAt(GradientEvaluator eval, GradientTile? tile, GradientEvaluator? maskEval, float x, float y)
    {
        float ix = x, iy = y;
        if (tile?.TryFold(ref ix, ref iy) == false) return default;
        var c = eval.ColorAt(ix, iy);
        if (maskEval == null) return c;
        var mc = maskEval.ColorAt(x, y);
        return (c.R * mc.A, c.G * mc.A, c.B * mc.A, c.A * mc.A);
    }

    /// <summary>Un-premultiplies and writes one RGBA texel.</summary>
    private static void WritePixel(byte[] rgba, int o, float pr, float pg, float pb, float a)
    {
        if (a <= 0f) { rgba[o] = 0; rgba[o + 1] = 0; rgba[o + 2] = 0; rgba[o + 3] = 0; return; }
        if (a > 1f) a = 1f;
        float inv = 1f / a;
        rgba[o] = ToByte(pr * inv);
        rgba[o + 1] = ToByte(pg * inv);
        rgba[o + 2] = ToByte(pb * inv);
        rgba[o + 3] = ToByte(a);
    }

    /// <summary>Clamps to 0..1 and rounds to a byte.</summary>
    private static byte ToByte(float v)
    {
        if (v <= 0f) return 0;
        if (v >= 1f) return 255;
        return (byte)MathF.Round(v * 255f);
    }

    /// <summary>Ceiling device size, at least one texel.</summary>
    private static int CeilToAtLeastOne(float v)
    {
        if (float.IsNaN(v) || v <= 0f) return 1;
        float c = MathF.Ceiling(v);
        return c < 1f ? 1 : (int)c;
    }

    private static int ClampToMax(int v) => v > MaxSide ? MaxSide : v;
}
