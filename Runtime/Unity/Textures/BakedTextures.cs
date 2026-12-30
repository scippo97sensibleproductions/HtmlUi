#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Paint;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Owns baked gradient and mask textures.</summary>
internal sealed class BakedTextures : IDisposable
{
    /// <summary>Live baked textures by cache id.</summary>
    private readonly Dictionary<int, Entry> textures = new();

    /// <summary>Gets the texture for a baked id, or null when the cache no longer holds it.</summary>
    public Texture2D? Get(int id, BakedTextureCache cache)
    {
        if (cache == null) return null;
        var baked = cache.Get(id);
        if (baked == null)
        {
            DestroyEntry(id);
            return null;
        }
        if (baked.Width <= 0 || baked.Height <= 0 || baked.Rgba == null) return null;
        if (textures.TryGetValue(id, out Entry? entry) && entry.Texture != null
            && entry.Texture.width == baked.Width && entry.Texture.height == baked.Height) return entry.Texture;

        if (entry != null && entry.Texture != null) UnityObjects.Release(entry.Texture);
        var tex = new Texture2D(baked.Width, baked.Height, TextureFormat.RGBA32, false, true)
        {
            name = "HtmlUiBaked" + id,
            filterMode = FilterMode.Bilinear,
            wrapMode = baked.Repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
        };
        int expected = baked.Width * baked.Height * 4;
        if (baked.Rgba.Count >= expected)
        {
            tex.LoadRawTextureData(baked.Rgba is byte[] raw ? raw : [.. baked.Rgba]);
        }
        else
        {
            byte[] padded = new byte[expected];
            for (int i = 0; i < baked.Rgba.Count; i++) padded[i] = baked.Rgba[i];
            tex.LoadRawTextureData(padded);
        }
        // Free the CPU copy: the managed Rgba in the cache remains the re-upload source.
        tex.Apply(false, true);
        textures[id] = new Entry { Texture = tex };
        return tex;
    }

    /// <summary>Destroys cached textures whose ids the cache no longer returns.</summary>
    public void Prune(BakedTextureCache cache)
    {
        if (cache == null) return;
        List<int>? dead = null;
        foreach (int id in textures.Keys)
        {
            if (cache.Get(id) == null) (dead ??= new List<int>()).Add(id);
        }
        if (dead == null) return;
        for (int i = 0; i < dead.Count; i++) DestroyEntry(dead[i]);
    }

    /// <summary>Releases every baked texture.</summary>
    public void Dispose()
    {
        foreach (var entry in textures.Values)
        {
            UnityObjects.Release(entry.Texture);
        }
        textures.Clear();
    }

    /// <summary>Destroys one baked texture and forgets it.</summary>
    private void DestroyEntry(int id)
    {
        if (textures.TryGetValue(id, out Entry? entry) && entry.Texture != null) UnityObjects.Release(entry.Texture);
        textures.Remove(id);
    }

    /// <summary>One created texture.</summary>
    private sealed class Entry
    {
        /// <summary>The uploaded texture.</summary>
        public required Texture2D Texture { get; init; }
    }
}
