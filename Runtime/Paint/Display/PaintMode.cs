#nullable enable
namespace HtmlUi.Paint;

/// <summary>Shader branch a vertex takes; values are written into the Mode texcoord.</summary>
public enum PaintMode { Solid = 0, Border = 1, Texture = 2, Glyph = 3, OuterShadow = 4, InsetShadow = 5, Layer = 6 }
