#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>Caches baked gradients and text shadows by value so a repaint with unchanged inputs never rebakes.</summary>
/// <param name="maxIdleBytes">How much is kept of what the page does not show now, such as the pattern of a control that had the focus.</param>
public sealed class BakedTextureCache(long maxIdleBytes = BakedTextureCache.DefaultIdleBytes)
{
    private const long DefaultIdleBytes = 16L * 1024 * 1024;

    /// <summary>An animated gradient makes a new small texture every frame; their number is limited too.</summary>
    private const int MaxIdleEntries = 64;

    /// <summary>Scratch list of entries that were not requested lately.</summary>
    private readonly List<Entry> idle = [];

    /// <summary>Budget for baked RGBA bytes; oldest entries are dropped first.</summary>
    private const long MaxBytes = 256L * 1024 * 1024;
    private long bytes;
    /// <summary>Requests to entries, for value-equality hits.</summary>
    private readonly Dictionary<BakeRequest, Entry> byKey = new();

    /// <summary>The same for blurred text shadows; both kinds share the limits.</summary>
    private readonly Dictionary<TextShadowRequest, Entry> byShadow = new();
    private readonly TextShadowBaker shadowBaker = new();

    /// <summary>Ids to entries, for TextureRef resolution.</summary>
    private readonly Dictionary<int, Entry> byId = new();
    private int nextId = 1;
    private int generation;

    /// <summary>One baked texture plus when it was last requested.</summary>
    private sealed class Entry
    {
        /// <summary>What it was baked from.</summary>
        public BakeRequest Key;

        /// <summary>What a text shadow was baked from; null for all others.</summary>
        public TextShadowRequest? Shadow;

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
        var entry = new Entry { Key = key, Texture = tex, LastRequestedGen = generation };
        byKey.Add(key, entry);
        Keep(entry);
        return id;
    }

    /// <summary>Returns the mask of a blurred text shadow, baking it when no equal request is cached.</summary>
    internal BakedTexture GetOrBake(in TextShadowRequest request)
    {
        if (byShadow.TryGetValue(request, out var hit))
        {
            hit.LastRequestedGen = generation;
            return hit.Texture;
        }

        var entry = new Entry { Shadow = request, Texture = shadowBaker.Bake(nextId++, request), LastRequestedGen = generation };
        byShadow.Add(request, entry);
        Keep(entry);
        return entry.Texture;
    }

    /// <summary>Counts a new entry and makes room for it.</summary>
    private void Keep(Entry entry)
    {
        byId.Add(entry.Texture.Id, entry);
        bytes += SizeOf(entry);
        if (bytes > MaxBytes) TrimToBudget();
    }

    /// <summary>Drops the oldest entries not requested since the previous Trim that are over the idle limits; ids are never reused.</summary>
    public void Trim()
    {
        generation++;
        int cutoff = generation - 1;
        long idleBytes = 0;
        idle.Clear();
        foreach (var entry in byId.Values)
        {
            if (entry.LastRequestedGen >= cutoff) continue;
            idle.Add(entry);
            idleBytes += SizeOf(entry);
        }
        if (idleBytes <= maxIdleBytes && idle.Count <= MaxIdleEntries) return;
        idle.Sort(static (a, b) => a.LastRequestedGen.CompareTo(b.LastRequestedGen));
        for (int i = 0; i < idle.Count && (idleBytes > maxIdleBytes || idle.Count - i > MaxIdleEntries); i++)
        {
            idleBytes -= SizeOf(idle[i]);
            Remove(idle[i]);
        }
        idle.Clear();
    }

    private static long SizeOf(Entry entry) => (long)entry.Texture.Width * entry.Texture.Height * 4;

    /// <summary>Drops oldest pre-current-frame entries until under budget; current-frame entries are never evicted.</summary>
    private void TrimToBudget()
    {
        var entries = new List<Entry>(byId.Values);
        entries.Sort(static (a, b) => a.LastRequestedGen.CompareTo(b.LastRequestedGen));
        foreach (var entry in entries)
        {
            if (bytes <= MaxBytes || entry.LastRequestedGen >= generation) break;
            Remove(entry);
        }
    }

    private void Remove(Entry entry)
    {
        if (!byId.Remove(entry.Texture.Id)) return;
        if (entry.Shadow is { } shadow) byShadow.Remove(shadow);
        else byKey.Remove(entry.Key);
        bytes -= SizeOf(entry);
        if (bytes < 0) bytes = 0;
    }
}
