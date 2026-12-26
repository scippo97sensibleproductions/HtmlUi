#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>Moves scroll positions for the wheel and to bring boxes into view.</summary>
internal sealed class ScrollController(Document document)
{
    /// <summary>Scrolls the innermost box that still has room; each axis looks for its own box.</summary>
    public bool Wheel(LayoutBox? under, float dx, float dy)
        => float.IsFinite(dx) && float.IsFinite(dy) && (WheelAxis(under, dx, horizontal: true) | WheelAxis(under, dy, horizontal: false));

    /// <summary>Scrolls every scrolling ancestor just enough to show the box, the innermost first.</summary>
    public bool ScrollIntoView(LayoutBox? box)
    {
        if (box == null) return false;
        bool moved = false;
        float x = box.X, y = box.Y;
        for (var ancestor = box.Parent; ancestor != null; ancestor = ancestor.Parent)
        {
            if (ancestor.Style.OverflowX != Overflow.Visible) moved |= ScrollTo(ancestor, Reveal(ancestor, x, box.Width, horizontal: true), horizontal: true);
            if (ancestor.Style.OverflowY != Overflow.Visible) moved |= ScrollTo(ancestor, Reveal(ancestor, y, box.Height, horizontal: false), horizontal: false);
            // Positions inside a box do not count its scrolling, so all of it is taken off, not only what changed here.
            x += ancestor.X - ancestor.ScrollX;
            y += ancestor.Y - ancestor.ScrollY;
        }
        return moved;
    }

    /// <summary>Scrolls the innermost box on one axis that can still move that way.</summary>
    private bool WheelAxis(LayoutBox? under, float delta, bool horizontal)
    {
        if (delta == 0f) return false;
        for (var box = under; box != null; box = box.Parent)
        {
            var overflow = horizontal ? box.Style.OverflowX : box.Style.OverflowY;
            if (overflow is Overflow.Auto or Overflow.Scroll && ScrollTo(box, Position(box, horizontal) + delta, horizontal)) return true;
        }
        return false;
    }

    /// <summary>The nearest position that shows a span; one larger than the view shows its start.</summary>
    private static float Reveal(LayoutBox box, float start, float size, bool horizontal)
    {
        float position = Position(box, horizontal), view = ViewSize(box, horizontal);
        start -= horizontal ? box.Border.Left : box.Border.Top;
        if (start < position || size >= view) return start;
        return Math.Max(position, start + size - view);
    }

    /// <summary>Returns false when the box is already there or has no more room.</summary>
    public bool ScrollTo(LayoutBox box, float position, bool horizontal)
    {
        float room = (horizontal ? box.ScrollWidth : box.ScrollHeight) - ViewSize(box, horizontal);
        position = Math.Clamp(position, 0f, Math.Max(room, 0f));
        if (position == Position(box, horizontal)) return false;
        if (horizontal) box.ScrollX = position;
        else box.ScrollY = position;
        document.Invalidate(DirtyFlags.Paint);
        box.Element?.DispatchEvent(new UiEvent("scroll", bubbles: false));
        return true;
    }

    private static float Position(LayoutBox box, bool horizontal) => horizontal ? box.ScrollX : box.ScrollY;

    /// <summary>The part of the content that is visible at once: the box inside its borders.</summary>
    private static float ViewSize(LayoutBox box, bool horizontal)
        => Math.Max(horizontal ? box.Width - box.Border.Left - box.Border.Right : box.Height - box.Border.Top - box.Border.Bottom, 0f);
}
