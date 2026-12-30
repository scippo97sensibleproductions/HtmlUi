#nullable enable
using System;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;

namespace HtmlUi.Cli;

/// <summary>Supplies glyph pages, baked textures and page images to the software rasteriser.</summary>
internal sealed class PageTextures : IRasterTextures
{
    private const int CheckerTileSize = 8;
    private const int CheckerTilesPerSide = 8;
    private const int CheckerSize = CheckerTileSize * CheckerTilesPerSide;

    private readonly GlyphAtlas atlas;
    private readonly BakedTextureCache baked;
    private readonly FolderImages images;
    /// <summary>Grey checker shown for runtime: textures, which have no file here.</summary>
    private readonly RasterTexture checker = BuildChecker();

    /// <summary>Binds the texture sources of one loaded page.</summary>
    public PageTextures(GlyphAtlas atlas, BakedTextureCache baked, FolderImages images)
    {
        this.atlas = atlas;
        this.baked = baked;
        this.images = images;
    }

    /// <summary>Returns the batch texture for one reference, or false when its source has none.</summary>
    public bool TryGet(in TextureRef texture, out RasterTexture result)
    {
        result = default;
        switch (texture.Kind)
        {
            case TextureKind.GlyphPage:
                return TryGlyphPage(texture.Id, out result);
            case TextureKind.Baked:
                return TryBaked(texture.Id, out result);
            case TextureKind.Image:
                return texture.Address is { } url && TryImage(url, texture.Repeat, texture.Pixelated, out result);
            default:
                return false;
        }
    }

    /// <summary>Atlas page as a single-channel texture.</summary>
    private bool TryGlyphPage(int pageIndex, out RasterTexture result)
    {
        result = default;
        if (pageIndex < 0 || pageIndex >= atlas.Pages.Count) return false;
        AtlasPage page = atlas.Pages[pageIndex];
        result = RasterTexture.Coverage((byte[])page.Pixels, GlyphAtlas.PageSize, GlyphAtlas.PageSize);
        return result.IsValid;
    }

    /// <summary>Baked texture by cache id.</summary>
    private bool TryBaked(int id, out RasterTexture result)
    {
        result = default;
        BakedTexture? texture = baked.Get(id);
        if (texture == null) return false;
        result = new RasterTexture((byte[])texture.Rgba, texture.Width, texture.Height, 4, texture.Repeat, false);
        return result.IsValid;
    }

    /// <summary>Decoded page image; runtime: URLs get the checker.</summary>
    private bool TryImage(string url, bool repeat, bool pixelated, out RasterTexture result)
    {
        result = default;
        if (RuntimeImage.TryGetName(url, out _))
        {
            result = new RasterTexture((byte[])checker.Data, checker.Width, checker.Height, 4, repeat, pixelated);
            return true;
        }
        RasterImage? image = images.Get(url);
        if (image == null) return false;
        result = new RasterTexture((byte[])image.Rgba, image.Width, image.Height, 4, repeat, pixelated);
        return result.IsValid;
    }

    /// <summary>64px response checkerboard for runtime: textures.</summary>
    private static RasterTexture BuildChecker()
    {
        byte[] data = new byte[CheckerSize * CheckerSize * 4];
        for (int y = 0; y < CheckerSize; y++)
        {
            for (int x = 0; x < CheckerSize; x++)
            {
                byte value = ((x / CheckerTileSize + y / CheckerTileSize) & 1) == 0 ? (byte)192 : (byte)128;
                int i = (y * CheckerSize + x) * 4;
                data[i] = value;
                data[i + 1] = value;
                data[i + 2] = value;
                data[i + 3] = 255;
            }
        }
        return RasterTexture.Rgba(data, CheckerSize, CheckerSize, repeat: true);
    }
}