#nullable enable
namespace HtmlUi.Paint;

/// <summary>
/// What one clip node cuts with. Rect clips are the overflow clips of always: the innermost may
/// stay in the shader, outer ones are cut on the CPU. Polygon clips (clip-path) are always cut
/// on the CPU by triangulating them, so no shader change is needed.
/// </summary>
internal enum ClipKind
{
    Rect,
    Polygon,
}
