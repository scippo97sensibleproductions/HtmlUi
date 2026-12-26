#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// One step of the paint sequence: what to paint, where, at which opacity, under which clip.
/// Clip is an index into the sequence's clip list, or -1 when the step has no clip.
/// </summary>
internal readonly record struct PaintStep(LayoutBox Box, PaintPhase Phase, Affine2D World, float Opacity, int Clip);
