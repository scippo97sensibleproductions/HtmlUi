#nullable enable
using System;
using System.IO;

namespace HtmlUi.Raster;

/// <summary>Reverses the five PNG scanline filters; unknown filter bytes are invalid data, never a crash.</summary>
internal static class PngFilter
{
    /// <summary>Reconstructs one scanline from its filtered bytes and the row above.</summary>
    public static void Unfilter(ReadOnlySpan<byte> line, ReadOnlySpan<byte> prev, int bpp, int filter, Span<byte> recon)
    {
        for (int i = 0; i < line.Length; i++)
        {
            int a = i >= bpp ? recon[i - bpp] : 0;
            int b = prev[i];
            int c = i >= bpp ? prev[i - bpp] : 0;
            int filt = line[i];
            int v;
            switch (filter)
            {
                case 0: v = filt; break;
                case 1: v = filt + a; break;
                case 2: v = filt + b; break;
                case 3: v = filt + (a + b) / 2; break;
                case 4: v = filt + Paeth(a, b, c); break;
                default: throw new InvalidDataException("Unknown PNG filter.");
            }
            recon[i] = (byte)(v & 0xFF);
        }
    }

    /// <summary>Paeth predictor: the closest of left/above/above-left to their sum.</summary>
    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }
}
