#nullable enable
namespace HtmlUi.Text;

/// <summary>One composite component placement.</summary>
internal readonly record struct CompositeComponent(int Glyph, float Dx, float Dy, float Xx, float Xy, float Yx, float Yy, bool More);
