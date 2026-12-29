#nullable enable
using HtmlUi.Css;
namespace HtmlUi.Paint;

/// <summary>
/// What a box hands to its children: the overflow and polygon clips for those in the flow.
/// Absolute and fixed children escape the overflow clips between them and their containing
/// block but keep every clip-path, so each kind has its own entry.
/// Opacity is the product down to here; it only tells what cannot be seen at all.
/// </summary>
internal readonly record struct PaintState(Affine2D World, float Opacity, int Clip, int PolygonClip, EscapeState Absolute, EscapeState Fixed, int Depth);
