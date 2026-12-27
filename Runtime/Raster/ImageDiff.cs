#nullable enable
using System;

namespace HtmlUi.Raster;

/// <summary>Scores how far two same-size images differ, for screenshot comparison.</summary>
public static class ImageDiff
{
    /// <summary>Compares two images, optionally writing a mismatch visualisation into diffOut.</summary>
    public static DiffResult Compare(RasterImage a, RasterImage b, int tolerance, RasterImage? diffOut)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Width != b.Width || a.Height != b.Height)
            throw new ArgumentException("Image sizes must match.");
        if (diffOut != null && (diffOut.Width != a.Width || diffOut.Height != a.Height))
            throw new ArgumentException("diffOut size must match.");

        int total = a.Width * a.Height;
        double errorSum = 0;
        int different = 0;
        int maxError = 0;
        for (int p = 0; p < total; p++)
        {
            int i = p * 4;
            int dr = Math.Abs(a.Rgba[i] - b.Rgba[i]);
            int dg = Math.Abs(a.Rgba[i + 1] - b.Rgba[i + 1]);
            int db = Math.Abs(a.Rgba[i + 2] - b.Rgba[i + 2]);
            int da = Math.Abs(a.Rgba[i + 3] - b.Rgba[i + 3]);
            int pixelMax = Math.Max(Math.Max(dr, dg), Math.Max(db, da));
            errorSum += (dr + dg + db + da) / 4.0;
            if (pixelMax > maxError) maxError = pixelMax;
            bool differs = pixelMax > tolerance;
            if (differs) different++;
            if (diffOut != null)
            {
                if (differs)
                {
                    diffOut.Rgba[i] = 255;
                    diffOut.Rgba[i + 1] = 0;
                    diffOut.Rgba[i + 2] = 255;
                    diffOut.Rgba[i + 3] = 255;
                }
                else
                {
                    diffOut.Rgba[i] = (byte)(a.Rgba[i] * 3 / 4);
                    diffOut.Rgba[i + 1] = (byte)(a.Rgba[i + 1] * 3 / 4);
                    diffOut.Rgba[i + 2] = (byte)(a.Rgba[i + 2] * 3 / 4);
                    diffOut.Rgba[i + 3] = 255;
                }
            }
        }
        double mean = total == 0 ? 0 : errorSum / total;
        double percent = total == 0 ? 0 : (double)different / total * 100.0;
        return new DiffResult(percent, mean, maxError);
    }
}
