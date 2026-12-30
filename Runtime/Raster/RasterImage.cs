#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Raster;

/// <summary>Straight-alpha RGBA framebuffer, row 0 = top, ready for PNG encoding or comparison.</summary>
public sealed class RasterImage
{
    /// <summary>Image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Straight-alpha RGBA bytes, row 0 at the top.</summary>
    public IReadOnlyList<byte> Rgba { get; }

    private readonly byte[] rgba;

    /// <summary>Creates a cleared image so callers fill it deterministically before use.</summary>
    public RasterImage(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        rgba = new byte[checked(width * height * 4)];
        Rgba = rgba;
    }

    /// <summary>Reads one pixel as four 0..255 channels.</summary>
    public (byte R, byte G, byte B, byte A) GetPixel(int x, int y)
    {
        int i = (y * Width + x) * 4;
        return (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]);
    }

    /// <summary>Writes one pixel from four 0..255 channels.</summary>
    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a)
    {
        int i = (y * Width + x) * 4;
        rgba[i] = r;
        rgba[i + 1] = g;
        rgba[i + 2] = b;
        rgba[i + 3] = a;
    }

    /// <summary>Fills the whole image with one colour so compositing starts from a known state.</summary>
    public void Clear(byte r, byte g, byte b, byte a)
    {
        for (int i = 0; i < rgba.Length; i += 4)
        {
            rgba[i] = r;
            rgba[i + 1] = g;
            rgba[i + 2] = b;
            rgba[i + 3] = a;
        }
    }
}
