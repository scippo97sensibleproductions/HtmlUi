#nullable enable
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;

namespace HtmlUi.Benchmarks;

/// <summary>Minimal IRasterTextures over glyph pages + baked cache (no file images needed for synthetic pages).</summary>
internal sealed class BenchTextures(GlyphAtlas atlas, BakedTextureCache baked) : IRasterTextures
{
    public bool TryGet(in TextureRef texture, out RasterTexture result)
    {
        result = default;
        switch (texture.Kind)
        {
            case TextureKind.GlyphPage:
                if (texture.Id < 0 || texture.Id >= atlas.Pages.Count) return false;
                result = RasterTexture.Coverage([.. atlas.Pages[texture.Id].Pixels], GlyphAtlas.PageSize, GlyphAtlas.PageSize);
                return result.IsValid;
            case TextureKind.Baked:
                var b = baked.Get(texture.Id);
                if (b == null) return false;
                result = new RasterTexture([.. b.Rgba], b.Width, b.Height, 4, b.Repeat, false);
                return result.IsValid;
            default:
                return false;
        }
    }
}
