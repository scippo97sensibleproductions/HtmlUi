#nullable enable
using System;

namespace HtmlUi.Paint;

/// <summary>A run of indices sharing one texture; batches are contiguous in the index buffer.</summary>
public readonly struct DrawBatch : IEquatable<DrawBatch>
{
    /// <summary>Texture shared by this run.</summary>
    public TextureRef Texture { get; }

    /// <summary>First index of the run.</summary>
    public int IndexStart { get; }

    /// <summary>Number of indices in the run.</summary>
    public int IndexCount { get; }

    /// <summary>
    /// Where the run is drawn: 0 is the page, higher numbers are transparent textures of the same size. Draw the layers
    /// first, from 1 up, each with its runs in order; a run shows only layers below its own.
    /// </summary>
    public int Layer { get; }

    /// <summary>Builds one batch.</summary>
    public DrawBatch(TextureRef texture, int indexStart, int indexCount, int layer = 0)
    {
        Texture = texture;
        IndexStart = indexStart;
        IndexCount = indexCount;
        Layer = layer;
    }

    /// <summary>Field-wise equality.</summary>
    public bool Equals(DrawBatch other)
        => Texture.Equals(other.Texture) && IndexStart == other.IndexStart && IndexCount == other.IndexCount && Layer == other.Layer;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is DrawBatch other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(Texture, IndexStart, IndexCount, Layer);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(DrawBatch left, DrawBatch right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(DrawBatch left, DrawBatch right) => !left.Equals(right);

    /// <summary>A copy with a different index count (the list entry is replaced, never mutated).</summary>
    public DrawBatch WithCount(int count) => new(Texture, IndexStart, count, Layer);

    /// <summary>A copy with a different texture.</summary>
    public DrawBatch WithTexture(TextureRef replacement) => new(replacement, IndexStart, IndexCount, Layer);

    /// <summary>The part from an index on, drawn into a layer.</summary>
    internal DrawBatch From(int index, int target) => new(Texture, index, IndexStart + IndexCount - index, target);
}
