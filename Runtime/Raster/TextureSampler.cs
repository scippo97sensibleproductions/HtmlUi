#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Raster;

/// <summary>Samples a batch texture at UV, handling clamp/repeat and pixelated mapping for the rasteriser.</summary>
internal static class TextureSampler
{
    /// <summary>Samples coverage as grey, RGBA nearest (pixelated) or premultiplied bilinear.</summary>
    public static Color4 Sample(in RasterTexture texture, float u, float v)
    {
        if (!texture.IsValid || texture.Width <= 0 || texture.Height <= 0)
            return new Color4(0f, 0f, 0f, 0f);
        if (texture.Channels == 1)
        {
            float c = SampleBilinearSingle(texture, u, v);
            return new Color4(c, c, c, 1f);
        }
        if (texture.Pixelated)
            return SampleNearestRgba(texture, u, v);
        return SampleBilinearRgba(texture, u, v);
    }

    /// <summary>Nearest texel, no filtering (image-rendering: pixelated).</summary>
    private static Color4 SampleNearestRgba(in RasterTexture t, float u, float v)
    {
        int x = WrapTexel(u, t.Width, t.Repeat);
        int y = WrapTexel(v, t.Height, t.Repeat);
        int i = (y * t.Width + x) * 4;
        return new Color4(t.Data[i] / 255f, t.Data[i + 1] / 255f, t.Data[i + 2] / 255f, t.Data[i + 3] / 255f);
    }

    /// <summary>Bilinear in premultiplied space, so transparent texels do not bleed colour.</summary>
    private static Color4 SampleBilinearRgba(in RasterTexture t, float u, float v)
    {
        float px = u * t.Width - 0.5f;
        float py = v * t.Height - 0.5f;
        int x0 = (int)Math.Floor(px), y0 = (int)Math.Floor(py);
        float fx = px - x0, fy = py - y0;
        float r = 0f, g = 0f, b = 0f, a = 0f;
        for (int dy = 0; dy <= 1; dy++)
        {
            float wy = dy == 0 ? 1f - fy : fy;
            if (wy == 0f) continue;
            int yy = WrapTexelIndex(y0 + dy, t.Height, t.Repeat);
            for (int dx = 0; dx <= 1; dx++)
            {
                float wx = dx == 0 ? 1f - fx : fx;
                if (wx == 0f) continue;
                int xx = WrapTexelIndex(x0 + dx, t.Width, t.Repeat);
                int i = (yy * t.Width + xx) * 4;
                float ta = t.Data[i + 3] / 255f;
                float w = wx * wy;
                r += w * (t.Data[i] / 255f * ta);
                g += w * (t.Data[i + 1] / 255f * ta);
                b += w * (t.Data[i + 2] / 255f * ta);
                a += w * ta;
            }
        }
        return PremultipliedToStraight(r, g, b, a);
    }

    /// <summary>Bilinear coverage for glyph pages.</summary>
    private static float SampleBilinearSingle(in RasterTexture t, float u, float v)
    {
        float px = u * t.Width - 0.5f;
        float py = v * t.Height - 0.5f;
        int x0 = (int)Math.Floor(px), y0 = (int)Math.Floor(py);
        float fx = px - x0, fy = py - y0;
        float c = 0f;
        for (int dy = 0; dy <= 1; dy++)
        {
            float wy = dy == 0 ? 1f - fy : fy;
            if (wy == 0f) continue;
            int yy = WrapTexelIndex(y0 + dy, t.Height, t.Repeat);
            for (int dx = 0; dx <= 1; dx++)
            {
                float wx = dx == 0 ? 1f - fx : fx;
                if (wx == 0f) continue;
                int xx = WrapTexelIndex(x0 + dx, t.Width, t.Repeat);
                c += wx * wy * (t.Data[yy * t.Width + xx] / 255f);
            }
        }
        return c;
    }

    /// <summary>Divides by alpha (transparent stays transparent black).</summary>
    private static Color4 PremultipliedToStraight(float pr, float pg, float pb, float a)
    {
        if (a <= 0f) return new Color4(0f, 0f, 0f, 0f);
        return new Color4(Math.Clamp(pr / a, 0f, 1f), Math.Clamp(pg / a, 0f, 1f), Math.Clamp(pb / a, 0f, 1f), a);
    }

    /// <summary>Texel index for a UV: clamped, or wrapped into the period when repeating.</summary>
    private static int WrapTexel(float uv, int size, bool repeat)
    {
        if (repeat)
        {
            float wrapped = uv - MathF.Floor(uv);
            int texel = (int)(wrapped * size);
            if (texel < 0) texel = 0;
            if (texel >= size) texel = size - 1;
            return texel;
        }
        float clamped = Math.Clamp(uv, 0f, 1f);
        int t = (int)(clamped * size);
        if (t >= size) t = size - 1;
        if (t < 0) t = 0;
        return t;
    }

    /// <summary>Wrapped/clamped texel index for bilinear neighbours.</summary>
    private static int WrapTexelIndex(int index, int size, bool repeat)
    {
        if (!repeat) return Math.Clamp(index, 0, size - 1);
        int m = index % size;
        return m < 0 ? m + size : m;
    }
}
