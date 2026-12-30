#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>One baked gradient, mask or text shadow, non-premultiplied RGBA, row 0 = top.</summary>
public sealed record BakedTexture
{
    /// <summary>Cache id used by TextureRef.</summary>
    public int Id { get; init; }

    /// <summary>Texture width in texels.</summary>
    public int Width { get; init; }

    /// <summary>Texture height in texels.</summary>
    public int Height { get; init; }

    /// <summary>Texels from the start of the text to the left edge of its shadow; 0 for gradients.</summary>
    public int Left { get; init; }

    /// <summary>Texels from the baseline down to the top edge of a text shadow; 0 for gradients.</summary>
    public int Top { get; init; }

    /// <summary>Straight (non-premultiplied) RGBA bytes, row 0 at the top.</summary>
    public IReadOnlyList<byte> Rgba { get; init; } = [];

    /// <summary>True when UVs outside 0..1 should tile instead of clamping.</summary>
    public bool Repeat { get; init; }
}
