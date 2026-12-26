#nullable enable
namespace HtmlUi.Text;

/// <summary>Packed rectangle for one glyph on one page, in texels.</summary>
internal readonly record struct PackedRect(int Page, int X, int Y, int Width, int Height);
