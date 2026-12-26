#nullable enable
using System;

namespace HtmlUi.Raster;

/// <summary>Straight-alpha RGBA framebuffer, row 0 = top, ready for PNG encoding or comparison.</summary>
public sealed class RasterImage
{
    /// <summary>Image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Straight-alpha RGBA bytes, row 0 at the top.</summary>
    public byte[] Rgba { get; }

    /// <summary>Creates a cleared image so callers fill it deterministically before use.</summary>
    public RasterImage(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        Width = width;
        Height = height;
        Rgba = new byte[checked(width * height * 4)];
    }

    /// <summary>Reads one pixel as four 0..255 channels.</summary>
    public (byte R, byte G, byte B, byte A) GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 4;
        return (Rgba[i], Rgba[i + 1], Rgba[i + 2], Rgba[i + 3]);
    }

    /// <summary>Writes one pixel from four 0..255 channels.</summary>
    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a)
    {
        int i = (y * Width + x) * 4;
        Rgba[i] = r;
        Rgba[i + 1] = g;
        Rgba[i + 2] = b;
        Rgba[i + 3] = a;
    }

    /// <summary>Fills the whole image with one colour so compositing starts from a known state.</summary>
    public void Clear(byte r, byte g, byte b, byte a)
    {
        for (int i = 0; i < Rgba.Length; i += 4)
        {
            Rgba[i] = r;
            Rgba[i + 1] = g;
            Rgba[i + 2] = b;
            Rgba[i + 3] = a;
        }
    }
}
