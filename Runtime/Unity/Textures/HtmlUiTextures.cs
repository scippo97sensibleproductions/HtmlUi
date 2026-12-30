#nullable enable
using System;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Text;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Facade over glyph pages, baked maps and page images.</summary>
internal sealed class HtmlUiTextures : IImageMetrics, IDisposable
{
    /// <summary>Atlas page textures.</summary>
    private readonly GlyphPageTextures glyphPages = new();

    /// <summary>Baked gradient/mask textures.</summary>
    private readonly BakedTextures baked = new();
    private readonly ImageTextures images;
    private readonly RuntimeTextures runtime;

    /// <summary>Creates the texture owner over a loader and the view-held runtime registrations.</summary>
    public HtmlUiTextures(IResourceLoader loader, Action<Diagnostic> report, RuntimeTextures runtime)
    {
        images = new ImageTextures(loader, report);
        this.runtime = runtime;
    }

    /// <summary>Resolves a texture reference to its texture and shader parameters.</summary>
    public ResolvedTexture Resolve(TextureRef reference, GlyphAtlas atlas, BakedTextureCache bakedCache)
    {
        return reference.Kind switch
        {
            TextureKind.GlyphPage => FromTexture(glyphPages.Get(reference.Id, atlas), false, false, false),
            TextureKind.Baked => FromTexture(baked.Get(reference.Id, bakedCache), false, reference.Repeat, false),
            TextureKind.Image => ResolveImage(reference),
            _ => ResolvedTexture.Missing,
        };
    }

    /// <summary>Uploads glyph pages whose Version changed since the last upload.</summary>
    public void SyncGlyphPages(GlyphAtlas atlas) => glyphPages.Sync(atlas);

    /// <summary>Destroys baked textures whose ids the cache no longer returns.</summary>
    public void PruneBaked(BakedTextureCache cache) => baked.Prune(cache);

    /// <summary>Reports the natural size of an image at this address for layout.</summary>
    public bool TryGetSize(string address, out float width, out float height)
    {
        if (RuntimeImage.TryGetName(address, out _)) return runtime.TryGetSize(address, out width, out height);
        return images.TryGetSize(address, out width, out height);
    }

    /// <summary>Releases created textures; registered runtime textures are not destroyed.</summary>
    public void Dispose()
    {
        glyphPages.Dispose();
        baked.Dispose();
        images.Dispose();
    }

    /// <summary>runtime: names go to the registry; file URLs decode (flipped, non-sRGB).</summary>
    private ResolvedTexture ResolveImage(TextureRef reference)
    {
        if (reference.Address is not { } url) return ResolvedTexture.Missing;
        if (RuntimeImage.TryGetName(url, out _))
        {
            ResolvedTexture resolved = runtime.Resolve(url);
            if (resolved.Texture == null) return ResolvedTexture.Missing;
            return new ResolvedTexture(resolved.Texture, resolved.FlipV, reference.Repeat, reference.Pixelated, resolved.IsSrgb);
        }
        Texture2D? tex = images.Get(url);
        if (tex == null) return ResolvedTexture.Missing;
        return new ResolvedTexture(tex, true, reference.Repeat, reference.Pixelated, false);
    }

    /// <summary>Wraps a texture or yields the missing placeholder.</summary>
    private static ResolvedTexture FromTexture(Texture? texture, bool flipV, bool repeat, bool pixelated)
    {
        return texture == null ? ResolvedTexture.Missing : new ResolvedTexture(texture, flipV, repeat, pixelated, false);
    }
}
