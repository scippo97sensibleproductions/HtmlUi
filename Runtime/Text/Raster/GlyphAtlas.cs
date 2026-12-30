#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Caches rasterised glyphs in pages so paint never rasterises twice; Reset drops everything on font change.</summary>
public sealed class GlyphAtlas
{
    public const int PageSize = 2048;

    private const int MaxPages = 4;

    /// <summary>Outline-to-coverage rasterizer.</summary>
    private readonly GlyphRasterizer rasterizer = new();

    /// <summary>Rectangles into pages, shelf by shelf.</summary>
    private readonly ShelfPacker packer = new(PageSize, MaxPages);

    /// <summary>Live pages in index order.</summary>
    private readonly List<AtlasPage> pages = [];

    /// <summary>Placed glyphs by key.</summary>
    private readonly Dictionary<GlyphKey, AtlasGlyph> cache = new();

    /// <summary>Keys refused for want of room, so they are not re-rasterised every frame.</summary>
    private readonly HashSet<GlyphKey> refused = [];
    private int generation;
    private int nextVersion = 1;

    /// <summary>Pages to upload.</summary>
    public IReadOnlyList<AtlasPage> Pages => pages;

    /// <summary>Bumps on every <see cref="Reset"/>; textures keyed by generation can drop stale pages.</summary>
    public int Generation => generation;

    /// <summary>True once a glyph found no room, so that text is missing.</summary>
    public bool IsTooSmall { get; private set; }

    /// <summary>When true, a glyph that finds no room is refused instead of replacing all others.</summary>
    public bool KeepsWhenFull { get; set; }

    /// <summary>Returns the atlas slot for a glyph at a size/subpixel phase, rasterising on a miss.</summary>
    public bool TryGet(FontFace face, int glyph, float pixelSize, int subpixelQuarter, out AtlasGlyph atlasGlyph)
    {
        atlasGlyph = default;
        if (face is null || !float.IsFinite(pixelSize) || pixelSize <= 0f) return false;

        float rounded = MathF.Round(pixelSize * 4f) * 0.25f;
        if (rounded <= 0f) return false;
        var key = new GlyphKey(face, glyph, rounded, ((subpixelQuarter % 4) + 4) % 4);

        if (cache.TryGetValue(key, out atlasGlyph)) return true;
        if (refused.Contains(key)) return false;

        GlyphOutline outline = face.Outline(glyph);
        if (!OutlineBounds.TryGet(outline, rounded, key.SubpixelQuarter * 0.25f, out _, out _, out int width, out int height))
        {
            // Empty glyphs (space) are cached but never force a page.
            atlasGlyph = new AtlasGlyph(0, 1, 1, 0, 0, 0, 0);
            cache[key] = atlasGlyph;
            return true;
        }

        if (width + 2 > PageSize || height + 2 > PageSize)
        {
            refused.Add(key);
            IsTooSmall = true;
            return false;
        }

        GlyphBitmap bmp = rasterizer.Rasterize(outline, rounded, key.SubpixelQuarter * 0.25f);
        return Place(key, bmp, out atlasGlyph);
    }

    /// <summary>Drops all pages and bumps Generation so stale paint invalidates.</summary>
    public void Reset()
    {
        pages.Clear();
        packer.Reset();
        cache.Clear();
        refused.Clear();
        generation++;
    }

    /// <summary>Packs one bitmap into a page; when all pages are full, starts over with empty ones.</summary>
    private bool Place(GlyphKey key, GlyphBitmap bmp, out AtlasGlyph placed)
    {
        placed = default;
        if (!packer.TryPack(bmp.Width, bmp.Height, out PackedRect rect))
        {
            if (!KeepsWhenFull) Reset();
            if (KeepsWhenFull || !packer.TryPack(bmp.Width, bmp.Height, out rect))
            {
                IsTooSmall = true;
                refused.Add(key);
                return false;
            }
        }
        EnsurePage(rect.Page);
        Blit(rect.Page, rect.X, rect.Y, bmp);
        placed = new AtlasGlyph(rect.Page, rect.X, rect.Y, bmp.Width, bmp.Height, bmp.Left, bmp.Top);
        cache[key] = placed;
        return true;
    }

    /// <summary>Creates pages up to the requested index with fresh monotonic versions.</summary>
    private void EnsurePage(int index)
    {
        while (pages.Count <= index)
        {
            pages.Add(new AtlasPage
            {
                Index = pages.Count,
                Pixels = new byte[PageSize * PageSize],
                Version = nextVersion++,
            });
        }
    }

    /// <summary>Copies one bitmap's coverage into its page under a fresh version for re-upload.</summary>
    private void Blit(int pageIndex, int x, int y, GlyphBitmap bmp)
    {
        AtlasPage page = pages[pageIndex];
        byte[] dst = (byte[])page.Pixels;
        byte[] src = (byte[])bmp.Coverage;
        for (int row = 0; row < bmp.Height; row++)
            Array.Copy(src, row * bmp.Width, dst, (y + row) * PageSize + x, bmp.Width);
        page.Version = nextVersion++;
    }
}
