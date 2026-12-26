#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Holds signed-area and cover buffers for one bitmap and converts them to clamped coverage.</summary>
internal sealed class CoverageAccumulator
{
    private float[] area = [];
    private float[] cover = [];
    private int stride;

    /// <summary>Ensures both buffers cover a width-by-height region (plus one spare column) and zeroes them.</summary>
    public void EnsureCapacity(int width, int height)
    {
        stride = width + 1;
        long cells = (long)stride * height;
        if (cells <= 0) return;
        if (area.Length < cells)
        {
            area = new float[cells];
            cover = new float[cells];
        }
        else
        {
            Array.Clear(area, 0, (int)cells);
            Array.Clear(cover, 0, (int)cells);
        }
    }

    /// <summary>Adds one signed-area slab and cover delta to a cell.</summary>
    public void Accum(int row, int cell, float area, float cover)
    {
        int i = row * stride + cell;
        this.area[i] += area;
        this.cover[i] += cover;
    }

    /// <summary>Sweeps west to east turning winding into coverage bytes.</summary>
    public byte[] ToCoverage(int width, int height)
    {
        byte[] coverage = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            int rowBase = y * stride;
            int outBase = y * width;
            float run = 0f;
            for (int x = 0; x < width; x++)
            {
                int i = rowBase + x;
                float cov = Math.Abs(area[i] + run);
                if (cov > 1f) cov = 1f;
                coverage[outBase + x] = (byte)Math.Round(cov * 255f);
                run += cover[i];
            }
        }
        return coverage;
    }
}
