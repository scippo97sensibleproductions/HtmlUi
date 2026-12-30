#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Finds what is under a point, with the paint order that also draws the page.</summary>
public static class HitTester
{
    /// <summary>
    /// The topmost box containing a CSS point, or null. Boxes are tested by walking the sequence
    /// backwards: inverse world into the border box, rounded corners, then every clip. A box whose
    /// own style turns pointer-events off does not receive the hit, but its descendants may.
    /// </summary>
    public static LayoutBox? HitTest(PaintOrder order, float cssX, float cssY)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (!float.IsFinite(cssX) || !float.IsFinite(cssY)) return null;
        var steps = order.Sequence.Steps;
        for (int i = steps.Count - 1; i >= 0; i--)
        {
            var step = steps[i];
            var box = step.Box;
            if (step.Phase != PaintPhase.Content || !box.Style.PointerEvents) continue;
            if (ContainsPoint(order.Sequence, step, cssX, cssY)) return box;
        }
        return null;
    }

    /// <summary>Border-box test in local space, then rounded corners, then the clip chain.</summary>
    private static bool ContainsPoint(PaintSequence sequence, in PaintStep step, float cssX, float cssY)
    {
        var box = step.Box;
        var inverse = step.World.Invert();
        var (lx, ly) = inverse.TransformPoint(cssX, cssY);
        float w = BoxTransforms.CleanSize(box.Width);
        float h = BoxTransforms.CleanSize(box.Height);
        if (w <= 0f || h <= 0f) return false;
        if (!float.IsFinite(lx) || !float.IsFinite(ly)) return false;
        if (lx < 0f || ly < 0f || lx > w || ly > h) return false;
        if (!InsideRounded(lx, ly, w, h, BoxGeometry.BorderRadii(box))) return false;
        return ClipTest.Contains(sequence, step.Clip, step.PolygonClip, cssX, cssY);
    }

    /// <summary>False only for points in the square of a corner that are outside its arc.</summary>
    private static bool InsideRounded(float x, float y, float width, float height, Corners<float> radii)
    {
        bool left = x < width / 2f, top = y < height / 2f;
        float radius = top ? (left ? radii.TopLeft : radii.TopRight) : (left ? radii.BottomLeft : radii.BottomRight);
        float fromCentreX = radius - (left ? x : width - x), fromCentreY = radius - (top ? y : height - y);
        return fromCentreX <= 0f || fromCentreY <= 0f || fromCentreX * fromCentreX + fromCentreY * fromCentreY <= radius * radius;
    }
}
