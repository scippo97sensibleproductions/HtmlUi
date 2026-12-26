#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Text;

/// <summary>Shaping result: glyphs plus total advance width in CSS px.</summary>
public sealed class ShapedText
{
    /// <summary>Glyphs in reading order, each at its pen position.</summary>
    public ImmutableArray<ShapedGlyph> Glyphs { get; init; } = [];

    /// <summary>Total advance including letter/word spacing after the last glyph.</summary>
    public float Width { get; init; }
}
