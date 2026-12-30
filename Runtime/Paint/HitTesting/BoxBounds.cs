#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Where boxes appear on the page, with every transform and scroll offset applied.</summary>
public static class BoxBounds
{
    /// <summary>The smallest upright rectangle around each visible border box, in paint order.</summary>
    public static void Collect(PaintOrder order, ICollection<(LayoutBox Box, PageRect Bounds)> output)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(output);
        output.Clear();
        foreach (var step in order.Sequence.Steps)
            if (step.Phase == PaintPhase.Content) output.Add((step.Box, Around(step)));
    }

    /// <summary>The smallest upright rectangle around a border box; false when the box is not visible.</summary>
    public static bool TryGetBounds(PaintOrder order, LayoutBox box, out PageRect bounds)
    {
        ArgumentNullException.ThrowIfNull(order);
        bounds = default;
        foreach (var step in order.Sequence.Steps)
        {
            if (step.Box != box) continue;
            bounds = Around(step);
            return true;
        }
        return false;
    }

    /// <summary>Turns a point of the page into px from the border box of a box; false when the box is not visible.</summary>
    public static bool TryGetLocal(PaintOrder order, LayoutBox box, float x, float y, out float localX, out float localY)
    {
        ArgumentNullException.ThrowIfNull(order);
        (localX, localY) = (0f, 0f);
        foreach (var step in order.Sequence.Steps)
        {
            if (step.Box != box) continue;
            (localX, localY) = step.World.Invert().TransformPoint(x, y);
            return true;
        }
        return false;
    }

    /// <summary>Axis-aligned bounds of the transformed border box (four corners).</summary>
    private static PageRect Around(in PaintStep step)
    {
        float width = BoxTransforms.CleanSize(step.Box.Width), height = BoxTransforms.CleanSize(step.Box.Height);
        var (x0, y0) = step.World.TransformPoint(0f, 0f);
        var (x1, y1) = step.World.TransformPoint(width, 0f);
        var (x2, y2) = step.World.TransformPoint(width, height);
        var (x3, y3) = step.World.TransformPoint(0f, height);
        float left = Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)), right = Math.Max(Math.Max(x0, x1), Math.Max(x2, x3));
        float top = Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)), bottom = Math.Max(Math.Max(y0, y1), Math.Max(y2, y3));
        return new PageRect(left, top, right - left, bottom - top);
    }
}
