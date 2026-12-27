#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Sweeps straight edges into a CoverageAccumulator as exact signed-area slices.</summary>
internal struct SliceRasterizer : IEdgeSink
{
    private readonly CoverageAccumulator acc;
    private readonly int width;
    private readonly int height;

    /// <summary>Sweeps edges of a width×height bitmap into the accumulator.</summary>
    public SliceRasterizer(CoverageAccumulator acc, int width, int height)
    {
        this.acc = acc;
        this.width = width;
        this.height = height;
    }

    /// <summary>Sweeps one edge row by row; rows outside the bitmap and horizontal edges contribute nothing.</summary>
    public void Edge(float x0, float y0, float x1, float y1)
    {
        float dy = y1 - y0;
        if (dy == 0f) return;
        float sign = dy > 0f ? 1f : -1f;
        if (sign < 0f)
        {
            (x0, x1) = (x1, x0);
            (y0, y1) = (y1, y0);
            dy = -dy;
        }
        float dydx = (x1 - x0) / dy;

        int yTop = Math.Max(0, (int)MathF.Floor(y0));
        int yBottom = Math.Min(height, (int)MathF.Ceiling(y1));
        for (int y = yTop; y < yBottom; y++)
        {
            float yLo = MathF.Max(y0, y);
            float yHi = MathF.Min(y1, y + 1f);
            if (yHi <= yLo) continue;
            Slice(y, yLo, yHi, x0 + (yLo - y0) * dydx, x0 + (yHi - y0) * dydx, sign);
        }
    }

    /// <summary>Accumulates one row slice, clamped to the bitmap so border edges keep exact coverage.</summary>
    private void Slice(int row, float yLo, float yHi, float xAtLo, float xAtHi, float sign)
    {
        float h = yHi - yLo;
        float wLimit = width;

        if (xAtLo == xAtHi)
        {
            float x = Math.Clamp(xAtLo, 0f, wLimit);
            int cell = Math.Clamp((int)MathF.Floor(x), 0, width);
            float fracX = cell < width ? x - cell : 0f;
            acc.Accum(row, cell, sign * (1f - fracX) * h, sign * h);
            return;
        }

        float xMin = MathF.Min(xAtLo, xAtHi);
        float xMax = MathF.Max(xAtLo, xAtHi);
        int firstCell = Math.Clamp((int)MathF.Floor(xMin), 0, width);
        int lastCell = Math.Clamp((int)MathF.Ceiling(xMax) - 1, 0, width);
        if (lastCell < firstCell) return;

        float dxSlice = xAtHi - xAtLo;
        if (!float.IsFinite(dxSlice) || MathF.Abs(dxSlice) < 1e-12f) return;
        if (!float.IsFinite(xAtLo) || !float.IsFinite(xAtHi)) return;
        for (int c = firstCell; c <= lastCell; c++)
        {
            float ya = yLo + (c - xAtLo) / dxSlice * h;
            float yb = yLo + (c + 1f - xAtLo) / dxSlice * h;
            float lo = Math.Clamp(Math.Min(ya, yb), yLo, yHi);
            float hi = Math.Clamp(Math.Max(ya, yb), yLo, yHi);
            float hPiece = hi - lo;
            float xa = xAtLo + (lo - yLo) / h * dxSlice;
            float xb = xAtLo + (hi - yLo) / h * dxSlice;
            float va = Math.Clamp(c + 1f - xa, 0f, 1f);
            float vb = Math.Clamp(c + 1f - xb, 0f, 1f);
            float trap = hPiece > 0f ? 0.5f * (va + vb) * hPiece : 0f;
            float tc = Math.Clamp((c - xAtLo) / dxSlice, 0f, 1f);
            float sat = dxSlice > 0f ? tc * h : (1f - tc) * h;
            float cover = c == lastCell ? sign * h : 0f;
            acc.Accum(row, c, sign * (trap + sat), cover);
        }
    }
}
