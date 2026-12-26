#nullable enable
namespace HtmlUi.Text;

/// <summary>Scan-converts glyph outlines to coverage at a device pixel size using reusable buffers.</summary>
public sealed class GlyphRasterizer
{
    /// <summary>Reusable coverage buffer; grown on demand, never shrunk.</summary>
    private readonly CoverageAccumulator acc = new();

    /// <summary>Rasterises an em-space outline; subpixelX shifts the glyph right in device px before coverage.</summary>
    public GlyphBitmap Rasterize(GlyphOutline outline, float pixelSize, float subpixelX)
    {
        if (!OutlineBounds.TryGet(outline, pixelSize, subpixelX, out int left, out int top, out int width, out int height))
            return GlyphBitmap.Empty;

        acc.EnsureCapacity(width, height);
        var sink = new SliceRasterizer(acc, width, height);
        OutlineFlattener.Flatten(outline.Contours, pixelSize, subpixelX - left, -top, sink);
        byte[] coverage = acc.ToCoverage(width, height);
        return new GlyphBitmap
        {
            Width = width,
            Height = height,
            Left = left,
            Top = top,
            Coverage = coverage,
        };
    }
}
