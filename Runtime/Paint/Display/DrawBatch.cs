#nullable enable
namespace HtmlUi.Paint;

/// <summary>A run of indices sharing one texture; batches are contiguous in the index buffer.</summary>
public readonly struct DrawBatch(TextureRef texture, int indexStart, int indexCount)
{
    /// <summary>Texture shared by this run.</summary>
    public TextureRef Texture { get; } = texture;

    /// <summary>First index of the run.</summary>
    public int IndexStart { get; } = indexStart;

    /// <summary>Number of indices in the run.</summary>
    public int IndexCount { get; } = indexCount;

    /// <summary>A copy with a different index count (the list entry is replaced, never mutated).</summary>
    public DrawBatch WithCount(int count) => new(Texture, IndexStart, count);

    /// <summary>A copy with a different texture.</summary>
    public DrawBatch WithTexture(TextureRef replacement) => new(replacement, IndexStart, IndexCount);
}
