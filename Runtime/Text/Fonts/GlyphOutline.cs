#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>TrueType contours of one glyph in em units, y up.</summary>
public sealed class GlyphOutline
{
    /// <summary>One point list per contour; empty for space and damaged glyphs.</summary>
    public IReadOnlyList<IReadOnlyList<GlyphPoint>> Contours { get; init; } = [];
}
