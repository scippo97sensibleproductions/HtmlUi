#nullable enable
using System;
using System.IO;

namespace HtmlUi.Raster;

/// <summary>Expands unfiltered scanlines to RGBA, applying tRNS transparency for grey, RGB and palette images.</summary>
internal static class PngPixels
{
    /// <summary>Expands one reconstructed row of any supported colour type into RGBA.</summary>
    public static void ExpandRow(ReadOnlySpan<byte> recon, int colorType, int channels, byte[]? palette, byte[]? trns, Span<byte> dstRow)
    {
        int width = dstRow.Length / 4;
        for (int x = 0; x < width; x++)
        {
            int dst = x * 4;
            int si = x * channels;
            if (colorType == 0)
            {
                byte g = recon[si];
                byte a = 255;
                if (trns != null && trns.Length >= 2)
                {
                    int transparent = (trns[0] << 8) | trns[1];
                    if (g == transparent) a = 0;
                }
                dstRow[dst] = g; dstRow[dst + 1] = g; dstRow[dst + 2] = g; dstRow[dst + 3] = a;
            }
            else if (colorType == 4)
            {
                byte g = recon[si];
                dstRow[dst] = g; dstRow[dst + 1] = g; dstRow[dst + 2] = g; dstRow[dst + 3] = recon[si + 1];
            }
            else if (colorType == 2)
            {
                byte r = recon[si], g = recon[si + 1], b = recon[si + 2];
                byte a = 255;
                if (trns != null && trns.Length >= 6)
                {
                    int tr = (trns[0] << 8) | trns[1];
                    int tg = (trns[2] << 8) | trns[3];
                    int tb = (trns[4] << 8) | trns[5];
                    if (r == tr && g == tg && b == tb) a = 0;
                }
                dstRow[dst] = r; dstRow[dst + 1] = g; dstRow[dst + 2] = b; dstRow[dst + 3] = a;
            }
            else if (colorType == 6)
            {
                dstRow[dst] = recon[si]; dstRow[dst + 1] = recon[si + 1]; dstRow[dst + 2] = recon[si + 2]; dstRow[dst + 3] = recon[si + 3];
            }
            else // palette
            {
                int idx = recon[si];
                int pi = idx * 3;
                if (palette == null || pi + 2 >= palette.Length)
                    throw new InvalidDataException("Palette index out of range.");
                dstRow[dst] = palette[pi]; dstRow[dst + 1] = palette[pi + 1]; dstRow[dst + 2] = palette[pi + 2];
                dstRow[dst + 3] = trns != null && idx < trns.Length ? trns[idx] : (byte)255;
            }
        }
    }
}
