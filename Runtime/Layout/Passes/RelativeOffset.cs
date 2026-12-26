#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Shifts a relatively positioned box by its insets, left winning over right and top over bottom.</summary>
internal static class RelativeOffset
{
    /// <summary>Sets the shift, which stays apart from the place in the flow.</summary>
    public static void Apply(LayoutBox box)
    {
        (box.ShiftX, box.ShiftY) = (0f, 0f);
        if (box.Style.Position != Position.Relative || box.Parent == null) return;
        Edges<Length> inset = box.Style.Inset;
        box.ShiftX = Offset(inset.Left, inset.Right, box.Parent.Width - box.Parent.EdgesX);
        box.ShiftY = Offset(inset.Top, inset.Bottom, box.Parent.Height - box.Parent.EdgesY);
    }

    /// <summary>Start inset wins; otherwise the negated end inset; percentages use the parent size.</summary>
    private static float Offset(in Length start, in Length end, float parentSize)
    {
        parentSize = Math.Max(0f, parentSize);
        if (start.Kind == LengthKind.Value) return BoxSizer.Finite(start.Resolve(parentSize, 0f));
        return end.Kind == LengthKind.Value ? -BoxSizer.Finite(end.Resolve(parentSize, 0f)) : 0f;
    }
}
