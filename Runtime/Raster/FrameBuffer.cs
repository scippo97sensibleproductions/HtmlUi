#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Raster;

/// <summary>Float premultiplied accumulation buffer; blending and final 8-bit resolve live here so the rasteriser stays geometry-only.</summary>
internal sealed class FrameBuffer
{
    /// <summary>Buffer width in pixels.</summary>
    public int Width { get; }

    /// <summary>Buffer height in pixels.</summary>
    public int Height { get; }

    /// <summary>Premultiplied float channels, four per pixel.</summary>
    private readonly float[] pixels;

    /// <summary>Creates a buffer prefilled with the premultiplied background.</summary>
    public FrameBuffer(int width, int height, Color4 background)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        Width = width;
        Height = height;
        // checked: a wrapping multiply must throw, never silently undersize the buffer.
        pixels = new float[checked(width * height * 4)];
        float br = background.R * background.A;
        float bg = background.G * background.A;
        float bb = background.B * background.A;
        float ba = background.A;
        for (int i = 0; i < width * height; i++)
        {
            pixels[i * 4] = br; pixels[i * 4 + 1] = bg; pixels[i * 4 + 2] = bb; pixels[i * 4 + 3] = ba;
        }
    }

    /// <summary>Premultiplied One/OneMinusSrcAlpha blend of one shaded pixel.</summary>
    public void Blend(int x, int y, float sr, float sg, float sb, float sa)
    {
        int idx = (y * Width + x) * 4;
        float inv = 1f - sa;
        pixels[idx] = sr + pixels[idx] * inv;
        pixels[idx + 1] = sg + pixels[idx + 1] * inv;
        pixels[idx + 2] = sb + pixels[idx + 2] * inv;
        pixels[idx + 3] = sa + pixels[idx + 3] * inv;
    }

    /// <summary>Premultiplied pixel, or transparent outside, as Texture2D.Load in the shader.</summary>
    public Color4 Load(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return new Color4(0f, 0f, 0f, 0f);
        int idx = (y * Width + x) * 4;
        return new Color4(pixels[idx], pixels[idx + 1], pixels[idx + 2], pixels[idx + 3]);
    }

    /// <summary>Un-premultiplies and rounds to 8-bit straight alpha.</summary>
    public void ResolveTo(RasterImage target)
    {
        byte[] rgba = target.Rgba;
        int count = Width * Height;
        for (int i = 0; i < count; i++)
        {
            float a = pixels[i * 4 + 3];
            float inv = a > 0f ? 1f / a : 0f;
            rgba[i * 4] = ToByte(pixels[i * 4] * inv);
            rgba[i * 4 + 1] = ToByte(pixels[i * 4 + 1] * inv);
            rgba[i * 4 + 2] = ToByte(pixels[i * 4 + 2] * inv);
            rgba[i * 4 + 3] = ToByte(a);
        }
    }

    /// <summary>Clamps to 0..1 and rounds to a byte.</summary>
    private static byte ToByte(float v)
    {
        if (v <= 0f) return 0;
        if (v >= 1f) return 255;
        return (byte)(v * 255f + 0.5f);
    }
}
