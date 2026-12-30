#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Coverage bitmap of one rasterised glyph; row 0 is the top row.</summary>
public sealed class GlyphBitmap
{
    /// <summary>The empty bitmap returned for outlines that draw nothing.</summary>
    public static readonly GlyphBitmap Empty = new() { Width = 0, Height = 0, Left = 0, Top = 0, Coverage = [] };

    /// <summary>Bitmap width in texels.</summary>
    public int Width { get; init; }

    /// <summary>Bitmap height in texels.</summary>
    public int Height { get; init; }

    /// <summary>Bearing from the pen to the left edge.</summary>
    public int Left { get; init; }

    /// <summary>Offset from the baseline up to the top edge.</summary>
    public int Top { get; init; }

    /// <summary>Coverage bytes, one per texel, row 0 at the top.</summary>
    public IReadOnlyList<byte> Coverage { get; init; } = [];
}
