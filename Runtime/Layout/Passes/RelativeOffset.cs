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
        if (box.Style.Position is not (Position.Relative or Position.Sticky) || box.Parent == null) return;
        Edges<Length> inset = box.Style.Inset;
        box.ShiftX = Offset(inset.Left, inset.Right, box.Parent.Width - box.Parent.EdgesX);
        box.ShiftY = Offset(inset.Top, inset.Bottom, box.Parent.Height - box.Parent.EdgesY);
        if (box.Style.Position == Position.Sticky) ApplySticky(box, inset);
    }

    /// <summary>Sticky: pulled back toward the nearest scrolling ancestor's visible edge, staying inside the parent.</summary>
    private static void ApplySticky(LayoutBox box, Edges<Length> inset)
    {
        LayoutBox? scroller = null;
        for (LayoutBox? at = box.Parent; at != null; at = at.Parent)
        {
            if (at.Style.OverflowY != Overflow.Visible || at.Style.OverflowX != Overflow.Visible) { scroller = at; break; }
        }
        if (scroller == null) return;
        LayoutBox parent = box.Parent!;
        float viewY = ViewTopOf(scroller);
        float viewBottom = viewY + ViewHeightOf(scroller);
        float y = PageTopOf(box);
        if (inset.Top.Kind == LengthKind.Value)
        {
            float top = inset.Top.Resolve(parent.Height - parent.EdgesY, 0f);
            float wanted = viewY + top;
            if (y < wanted) box.ShiftY += Math.Min(wanted - y, Math.Max(0f, ParentBottomOf(parent) - (y + box.Height)));
        }
        else if (inset.Bottom.Kind == LengthKind.Value)
        {
            float bottom = inset.Bottom.Resolve(parent.Height - parent.EdgesY, 0f);
            float wanted = viewBottom - bottom - box.Height;
            if (y > wanted) box.ShiftY -= Math.Min(y - wanted, Math.Max(0f, y - PageTopOf(parent)));
        }
        float viewX = ViewLeftOf(scroller);
        float viewRight = viewX + ViewWidthOf(scroller);
        float x = PageLeftOf(box);
        if (inset.Left.Kind == LengthKind.Value)
        {
            float left = inset.Left.Resolve(parent.Width - parent.EdgesX, 0f);
            float wanted = viewX + left;
            if (x < wanted) box.ShiftX += Math.Min(wanted - x, Math.Max(0f, ParentRightOf(parent) - (x + box.Width)));
        }
        else if (inset.Right.Kind == LengthKind.Value)
        {
            float right = inset.Right.Resolve(parent.Width - parent.EdgesX, 0f);
            float wanted = viewRight - right - box.Width;
            if (x > wanted) box.ShiftX -= Math.Min(x - wanted, Math.Max(0f, x - PageLeftOf(parent)));
        }
    }

    private static float PageTopOf(LayoutBox box)
    {
        float y = 0f;
        for (LayoutBox? at = box; at != null; at = at.Parent) y += at.Y - at.ScrollY + at.ShiftY;
        return y;
    }

    private static float PageLeftOf(LayoutBox box)
    {
        float x = 0f;
        for (LayoutBox? at = box; at != null; at = at.Parent) x += at.X - at.ScrollX + at.ShiftX;
        return x;
    }

    private static float ParentBottomOf(LayoutBox parent) => PageTopOf(parent) + parent.Height - parent.Border.Bottom;
    private static float ParentRightOf(LayoutBox parent) => PageLeftOf(parent) + parent.Width - parent.Border.Right;

    private static float ViewTopOf(LayoutBox scroller) => PageTopOf(scroller) + scroller.Border.Top;
    private static float ViewLeftOf(LayoutBox scroller) => PageLeftOf(scroller) + scroller.Border.Left;
    private static float ViewHeightOf(LayoutBox scroller) => Math.Max(0f, scroller.Height - scroller.Border.Top - scroller.Border.Bottom);
    private static float ViewWidthOf(LayoutBox scroller) => Math.Max(0f, scroller.Width - scroller.Border.Left - scroller.Border.Right);

    /// <summary>Start inset wins; otherwise the negated end inset; percentages use the parent size.</summary>
    private static float Offset(in Length start, in Length end, float parentSize)
    {
        parentSize = Math.Max(0f, parentSize);
        if (start.Kind == LengthKind.Value) return BoxSizer.Finite(start.Resolve(parentSize, 0f));
        return end.Kind == LengthKind.Value ? -BoxSizer.Finite(end.Resolve(parentSize, 0f)) : 0f;
    }
}
