#nullable enable
using HtmlUi.Css;
namespace HtmlUi.Paint;

/// <summary>
/// What a box hands to its children: Clip and World for those in the flow. Absolute and fixed children ignore the
/// clips and scroll offsets of boxes between them and their containing block, so each kind has its own entry.
/// </summary>
internal readonly record struct PaintState(Affine2D World, float Opacity, int Clip, EscapeState Absolute, EscapeState Fixed, int Depth);
