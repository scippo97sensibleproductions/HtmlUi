#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Computes a glyph's device-space bitmap box, rejecting non-finite points and empty outlines.</summary>
internal static class OutlineBounds
{
    /// <summary>Returns the bitmap box for an outline, or false when the outline draws nothing.</summary>
    public static bool TryGet(GlyphOutline outline, float pixelSize, float subpixelX, out int left, out int top, out int width, out int height)
    {
        left = 0; top = 0; width = 0; height = 0;
        if (outline?.Contours is not { Length: > 0 } contours) return false;
        if (pixelSize <= 0f || !float.IsFinite(pixelSize) || !float.IsFinite(subpixelX)) return false;

        float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
        float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
        bool any = false;
        foreach (GlyphPoint[] contour in contours)
        {
            if (contour is null) continue;
            foreach (GlyphPoint p in contour)
            {
                if (!float.IsFinite(p.X) || !float.IsFinite(p.Y)) return false;
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
                any = true;
            }
        }
        if (!any || maxX <= minX || maxY <= minY) return false;

        left = (int)MathF.Floor(minX * pixelSize + subpixelX);
        top = (int)MathF.Floor(-maxY * pixelSize);
        width = (int)MathF.Ceiling(maxX * pixelSize + subpixelX) - left;
        height = (int)MathF.Ceiling(-minY * pixelSize) - top;
        return width > 0 && height > 0 && (long)width * height <= 64L * 1024 * 1024;
    }
}
