#nullable enable
namespace HtmlUi.Text;

/// <summary>Atlas cache identity: face, glyph, quarter-rounded pixel size and subpixel quarter.</summary>
internal readonly record struct GlyphKey(FontFace Face, int Glyph, float PixelSize, int SubpixelQuarter);
