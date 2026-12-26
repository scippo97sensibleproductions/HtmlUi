#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>Caches baked gradient textures by value so a repaint with unchanged inputs never rebakes.</summary>
public sealed class BakedTextureCache
{
    /// <summary>Requests to entries, for value-equality hits.</summary>
    private readonly Dictionary<BakeRequest, Entry> byKey = new();

    /// <summary>Ids to entries, for TextureRef resolution.</summary>
    private readonly Dictionary<int, Entry> byId = new();
    private int nextId = 1;
    private int generation;

    /// <summary>One baked texture plus when it was last requested.</summary>
    private sealed class Entry
    {
        /// <summary>Lazy texture (textures above the size cap stay unbacked).</summary>
        public required BakedTexture Texture;

        /// <summary>Generation of the last request, for trimming.</summary>
        public int LastRequestedGen;
    }

    /// <summary>Returns the texture for an id, or null after it has been trimmed.</summary>
    public BakedTexture? Get(int id) => byId.TryGetValue(id, out var e) ? e.Texture : null;

    /// <summary>Returns the id of the bitmap for a request, baking it when no equal request is cached.</summary>
    public int GetOrBake(in BakeRequest r)
    {
        var key = r;
        if (byKey.TryGetValue(key, out var hit))
        {
            hit.LastRequestedGen = generation;
            return hit.Texture.Id;
        }

        int id = nextId++;
        var tex = GradientBaker.Bake(id, r);
        var entry = new Entry { Texture = tex, LastRequestedGen = generation };
        byKey.Add(key, entry);
        byId.Add(id, entry);
        return id;
    }

    /// <summary>Drops every entry not requested since the previous Trim; ids are never reused.</summary>
    public void Trim()
    {
        generation++;
        int cutoff = generation - 1;
        List<BakeRequest>? dead = null;
        foreach (var (k, e) in byKey)
        {
            if (e.LastRequestedGen < cutoff) (dead ??= new List<BakeRequest>()).Add(k);
        }
        if (dead == null) return;
        foreach (var k in dead)
        {
            if (byKey.TryGetValue(k, out var e))
            {
                byKey.Remove(k);
                byId.Remove(e.Texture.Id);
            }
        }
    }
}
