#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Text;

/// <summary>Registry of loaded faces by family, weight and italic style.</summary>
public sealed class FontLibrary
{
    private sealed class Entry
    {
        /// <summary>One registered face under its normalized key.</summary>
        internal Entry(string family, int weight, bool italic, FontFace face)
        {
            Family = family;
            Weight = weight;
            Italic = italic;
            Face = face;
        }

        /// <summary>Normalized (trimmed, lower-case) family name.</summary>
        internal string Family { get; }

        /// <summary>Numeric weight of the face.</summary>
        internal int Weight { get; }

        /// <summary>True for italic/oblique faces.</summary>
        internal bool Italic { get; }

        /// <summary>The registered face itself.</summary>
        internal FontFace Face { get; }
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<string> familyOrder = new List<string>();
    private readonly Dictionary<FontRequest, FontChain> cache = [];

    /// <summary>A face with entries that cannot be read, or null while all is well. Only entries that a text needed are looked at.</summary>
    public FontFace? DamagedFace => entries.Find(static e => e.Face.IsDamaged)?.Face;

    /// <summary>Registers a face under a family/weight/style key.</summary>
    public void Register(string family, int weight, bool italic, FontFace face)
    {
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(face);
        string key = ToLowerAscii(family.Trim());
        if (!ContainsFamily(key))
            familyOrder.Add(key);
        entries.Add(new Entry(key, weight, italic, face));
        cache.Clear();
    }

    /// <summary>Resolves a CSS font-family list to the best matching stack; null while no font is registered.</summary>
    public FontChain? Match(ImmutableArray<string> families, int weight, bool italic)
    {
        if (entries.Count == 0) return null;
        var request = new FontRequest(families, weight, italic);
        if (cache.TryGetValue(request, out FontChain? cached))
            return cached;
        var faces = new List<FontFace>();
        var seenFaces = new HashSet<FontFace>();
        foreach (string raw in families)
        {
            string wanted = NormalizeFamily(raw);
            if (wanted.Length == 0) continue;
            FontFace? best = BestForFamily(wanted, weight, italic);
            if (best is not null && seenFaces.Add(best)) faces.Add(best);
        }
        foreach (string family in familyOrder)
        {
            FontFace? best = BestForFamily(family, weight, italic);
            if (best is not null && seenFaces.Add(best))
                faces.Add(best);
        }
        var stack = new FontChain(faces.ToArray());
        cache[request] = stack;
        return stack;
    }

    /// <summary>True when the normalized family is already registered (for first-seen order).</summary>
    private bool ContainsFamily(string normalized)
    {
        foreach (string family in familyOrder)
        {
            if (string.Equals(family, normalized, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>Trims, unquotes and lower-cases a family name for comparison.</summary>
    private static string NormalizeFamily(string raw)
    {
        if (raw is null)
            return string.Empty;
        string value = ToLowerAscii(raw.Trim().Trim('\'', '"').Trim());
        return value;
    }

    // Family keys are compared ordinally; fold A-Z by hand so the key never depends on the locale (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    /// <summary>Best face of one family: style match first, then CSS weight distance, then registration order.</summary>
    private FontFace? BestForFamily(string family, int weight, bool italic)
    {
        FontFace? best = null;
        int bestScore = int.MaxValue;
        int bestOrder = int.MaxValue;
        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            if (!string.Equals(entry.Family, family, StringComparison.Ordinal))
                continue;
            bool styleMismatch = entry.Italic != italic;
            int stretch = WeightDistance(entry.Weight, weight);
            // Style preference dominates weight: requested italic wins, otherwise the other one.
            int score = (styleMismatch ? 100000 : 0) + stretch;
            if (score < bestScore || (score == bestScore && i < bestOrder))
            {
                bestScore = score;
                bestOrder = i;
                best = entry.Face;
            }
        }
        return best;
    }

    // CSS weight matching order as a distance: lower is preferred.
    private static int WeightDistance(int candidate, int requested)
    {
        if (candidate == requested)
            return 0;
        if (requested >= 400 && requested <= 500)
        {
            // Weights from requested up to 500 ascending first.
            if (candidate > requested && candidate <= 500)
                return candidate - requested;
            // Then weights below requested descending.
            if (candidate < requested)
                return 1000 + (requested - candidate);
            // Then weights above 500 ascending.
            return 2000 + (candidate - requested);
        }
        if (requested < 400)
        {
            // Below requested descending, then above ascending.
            if (candidate < requested)
                return requested - candidate;
            return 1000 + (candidate - requested);
        }
        // Requested above 500: above ascending, then below descending.
        if (candidate > requested)
            return candidate - requested;
        return 1000 + (requested - candidate);
    }
}
