#nullable enable
namespace HtmlUi.Paint;

/// <summary>A run of indices sharing one texture; batches are contiguous in the index buffer.</summary>
public readonly struct DrawBatch(TextureRef texture, int indexStart, int indexCount, int layer = 0)
{
    /// <summary>Texture shared by this run.</summary>
    public TextureRef Texture { get; } = texture;

    /// <summary>First index of the run.</summary>
    public int IndexStart { get; } = indexStart;

    /// <summary>Number of indices in the run.</summary>
    public int IndexCount { get; } = indexCount;

    /// <summary>
    /// Where the run is drawn: 0 is the page, higher numbers are transparent textures of the same size. Draw the layers
    /// first, from 1 up, each with its runs in order; a run shows only layers below its own.
    /// </summary>
    public int Layer { get; } = layer;

    /// <summary>A copy with a different index count (the list entry is replaced, never mutated).</summary>
    public DrawBatch WithCount(int count) => new(Texture, IndexStart, count, Layer);

    /// <summary>A copy with a different texture.</summary>
    public DrawBatch WithTexture(TextureRef replacement) => new(replacement, IndexStart, IndexCount, Layer);

    /// <summary>The part from an index on, drawn into a layer.</summary>
    internal DrawBatch From(int index, int target) => new(Texture, index, IndexStart + IndexCount - index, target);
}
