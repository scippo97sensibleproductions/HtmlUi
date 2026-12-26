#nullable enable
namespace HtmlUi.Paint;

/// <summary>A run of indices sharing one texture; batches are contiguous in the index buffer.</summary>
public struct DrawBatch
{
    public TextureRef Texture;
    public int IndexStart;
    public int IndexCount;
}
