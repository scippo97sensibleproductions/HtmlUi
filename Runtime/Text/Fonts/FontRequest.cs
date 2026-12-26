#nullable enable
using System;
using System.Collections.Immutable;
using System.Linq;

namespace HtmlUi.Text;

/// <summary>A font-family list with weight and style, compared by its names without regard to case, as CSS compares them.</summary>
internal readonly struct FontRequest(ImmutableArray<string> families, int weight, bool italic) : IEquatable<FontRequest>
{
    private readonly ImmutableArray<string> families = families;
    private readonly int weight = weight;
    private readonly bool italic = italic;

    /// <summary>Same weight, style, and family names (case-insensitive).</summary>
    public bool Equals(FontRequest other)
        => weight == other.weight && italic == other.italic && (families == other.families || families.SequenceEqual(other.families, StringComparer.OrdinalIgnoreCase));

    /// <summary>Typed equality for boxed callers.</summary>
    public override bool Equals(object? obj) => obj is FontRequest other && Equals(other);

    /// <summary>Consistent with <see cref="Equals(FontRequest)"/>: family names hash case-insensitively.</summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(weight);
        hash.Add(italic);
        for (int i = 0; i < families.Length; i++) hash.Add(families[i], StringComparer.OrdinalIgnoreCase);
        return hash.ToHashCode();
    }
}
