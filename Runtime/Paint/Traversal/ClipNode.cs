#nullable enable
using HtmlUi.Css;
namespace HtmlUi.Paint;

/// <summary>
/// One clip of the paint sequence. Rect is in the clip box's local coordinates; Inverse maps a CSS
/// point back into them; Parent is the next clip outwards, or -1 for the outermost clip.
/// </summary>
internal readonly record struct ClipNode(ClipRect Rect, Affine2D Inverse, int Parent);
