#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>Caches baked gradient textures by value so a repaint with unchanged inputs never rebakes.</summary>
public sealed class BakedTextureCache
{
    /// <summary>Budget for baked RGBA bytes; oldest entries are dropped first.</summary>
    private const long MaxBytes = 256L * 1024 * 1024;
    private long bytes;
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
        bytes += (long)tex.Width * tex.Height * 4;
        if (bytes > MaxBytes) TrimToBudget();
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
        foreach (var k in dead) Remove(k);
    }

    /// <summary>Drops oldest pre-current-frame entries until under budget; current-frame entries are never evicted.</summary>
    private void TrimToBudget()
    {
        var keys = new List<BakeRequest>(byKey.Keys);
        keys.Sort((a, b) => byKey[a].LastRequestedGen.CompareTo(byKey[b].LastRequestedGen));
        foreach (var k in keys)
        {
            if (bytes <= MaxBytes) break;
            if (byKey.TryGetValue(k, out var e) && e.LastRequestedGen >= generation) continue;
            Remove(k);
        }
    }

    private void Remove(BakeRequest k)
    {
        if (!byKey.TryGetValue(k, out var e)) return;
        byKey.Remove(k);
        byId.Remove(e.Texture.Id);
        bytes -= (long)e.Texture.Width * e.Texture.Height * 4;
        if (bytes < 0) bytes = 0;
    }
}
