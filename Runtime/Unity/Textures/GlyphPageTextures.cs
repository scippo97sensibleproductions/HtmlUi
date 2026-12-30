#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Text;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Owns glyph atlas pages as R8 textures.</summary>
internal sealed class GlyphPageTextures : IDisposable
{
    /// <summary>Glyph textures by atlas page index.</summary>
    private readonly Dictionary<int, Entry> pages = new();

    /// <summary>Uploads every atlas page whose Version changed since the last upload.</summary>
    public void Sync(GlyphAtlas atlas)
    {
        if (atlas?.Pages == null) return;
        // The atlas starts over with fewer pages when it was full.
        for (int i = pages.Count - 1; i >= atlas.Pages.Count; i--)
        {
            if (pages.Remove(i, out Entry? surplus) && surplus.Texture != null) UnityObjects.Release(surplus.Texture);
        }
        for (int i = 0; i < atlas.Pages.Count; i++)
        {
            var page = atlas.Pages[i];
            if (page != null) Get(page.Index, atlas);
        }
    }

    /// <summary>Gets the texture for one page, uploading when its Version moved.</summary>
    public Texture2D? Get(int pageIndex, GlyphAtlas atlas)
    {
        if (atlas?.Pages == null || pageIndex < 0 || pageIndex >= atlas.Pages.Count) return null;
        var page = atlas.Pages[pageIndex];
        if (page?.Pixels == null || page.Pixels.Count == 0) return null;
        if (pages.TryGetValue(pageIndex, out Entry? entry) && entry.Texture != null && entry.Version == page.Version) return entry.Texture;

        int size = GlyphAtlas.PageSize;
        if (entry == null || entry.Texture == null)
        {
            var tex = new Texture2D(size, size, TextureFormat.R8, false, true)
            {
                name = "HtmlUiGlyphPage" + pageIndex,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            entry = new Entry { Texture = tex, Version = -1 };
            pages[pageIndex] = entry;
        }
        Upload(entry.Texture, page.Pixels, size * size);
        entry.Version = page.Version;
        return entry.Texture;
    }

    /// <summary>Releases every glyph texture.</summary>
    public void Dispose()
    {
        foreach (var entry in pages.Values)
        {
            UnityObjects.Release(entry.Texture);
        }
        pages.Clear();
    }

    /// <summary>Loads raw coverage (zero-padded when short) without mipmaps. Keeps the CPU copy (Apply false) because glyphs upload in place; dirty-rect upload would need a different texture update path.</summary>
    private static void Upload(Texture2D texture, IReadOnlyList<byte> pixels, int expected)
    {
        if (pixels.Count >= expected)
        {
            texture.LoadRawTextureData(pixels is byte[] raw ? raw : [.. pixels]);
        }
        else
        {
            byte[] padded = new byte[expected];
            for (int i = 0; i < pixels.Count; i++) padded[i] = pixels[i];
            texture.LoadRawTextureData(padded);
        }
        texture.Apply(false, false);
    }

    /// <summary>One glyph page texture plus the atlas version uploaded.</summary>
    private sealed class Entry
    {
        /// <summary>The uploaded texture.</summary>
        public required Texture2D Texture { get; init; }

        /// <summary>Last uploaded page version.</summary>
        public int Version { get; set; }
    }
}
