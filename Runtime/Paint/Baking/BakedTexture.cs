#nullable enable
namespace HtmlUi.Paint;

/// <summary>One baked gradient/mask bitmap in device px, non-premultiplied RGBA, row 0 = top.</summary>
public sealed record BakedTexture
{
    /// <summary>Cache id used by TextureRef.</summary>
    public int Id { get; init; }

    /// <summary>Texture width in texels.</summary>
    public int Width { get; init; }

    /// <summary>Texture height in texels.</summary>
    public int Height { get; init; }

    /// <summary>Straight (non-premultiplied) RGBA bytes, row 0 at the top.</summary>
    public byte[] Rgba { get; init; } = [];

    /// <summary>True when UVs outside 0..1 should tile instead of clamping.</summary>
    public bool Repeat { get; init; }
}
