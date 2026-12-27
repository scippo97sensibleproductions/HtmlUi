#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// One step of the paint sequence: what to paint, where, at which opacity, under which clips.
/// Clip is the innermost overflow clip index, or -1 when the step has none; PolygonClip is the
/// innermost clip-path index (a positioned box keeps its ancestors' polygon clips even when it
/// escapes their overflow clips), or -1 when the step has none.
/// </summary>
internal readonly record struct PaintStep(LayoutBox Box, PaintPhase Phase, Affine2D World, float Opacity, int Clip, int PolygonClip)
{
    /// <summary>Builds a step without a clip-path clip.</summary>
    public PaintStep(LayoutBox box, PaintPhase phase, Affine2D world, float opacity, int clip)
        : this(box, phase, world, opacity, clip, -1)
    {
    }
}
