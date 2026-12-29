#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>A drag without a pointer: the focus walks over the places to drop on and carries the element along.</summary>
internal sealed class KeyDrag(Document document, DragController drag, FocusController focus, FocusNavigator navigator, Func<PaintOrder?> paintOrder, Func<Element, bool> moveFocus)
{
    /// <summary>The picture floats this far up and to the right of its place, so that it looks lifted.</summary>
    private const float LiftPx = 12f;

    private readonly List<(LayoutBox Box, PageRect Bounds)> boxes = [];
    private Element? origin;
    private Element? stop;
    private bool returnsToOrigin;

    /// <summary>True while an element is carried.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Picks up the focused draggable, or the first one inside the focused element. False when there is none.</summary>
    public bool Grab()
    {
        if (focus.Focused is not { } focused) return false;
        var source = DragRules.DraggableAt(focused) ?? focused.Subtree().FirstOrDefault(DragRules.CanDrag);
        if (source?.GetBox() is not { } box || BoundsOf(source) is not { } bounds) return false;
        IsActive = true;
        (origin, stop) = (focused, null);
        if (!drag.Start(source, box.Width / 2f - LiftPx, box.Height / 2f + LiftPx, bounds.CenterX, bounds.CenterY)) return IsActive = false;
        MoveTo(focused.Closest(DragRules.IsStop) ?? focused);
        return true;
    }

    /// <summary>Goes to the next place in a direction; false when there is none.</summary>
    public bool Navigate(NavDirection direction) => MoveTo(navigator.Next(direction, DragRules.IsStop));

    /// <summary>Goes to the next place in the order of the page.</summary>
    public bool MoveOn(bool backwards) => MoveTo(TabOrder.Next(document, focus.Modal, focus.Focused, backwards, DragRules.IsStop));

    /// <summary>Drops where the focus is; at a place that does not accept, the element stays where it was.</summary>
    public void Place()
    {
        IsActive = false;
        returnsToOrigin = false; // The listeners may already bring the page up to date.
        returnsToOrigin = !drag.Drop();
    }

    /// <summary>Ends the drag without a drop.</summary>
    public void Cancel()
    {
        IsActive = false;
        returnsToOrigin = true;
        drag.Cancel();
    }

    /// <summary>Follows places that moved or went away, and brings the focus to a good place after the end.</summary>
    public void Refresh()
    {
        if (!IsActive)
        {
            if (stop != null) Settle(stop);
            return;
        }
        // A place that went away took the focus with it; the element is then carried back to where it lies.
        if (focus.Focused == null && (drag.Source?.Closest(DragRules.IsStop) ?? origin) is { } home) moveFocus(home);
        if (!IsActive) return;
        var at = focus.Focused;
        var (x, y) = at != null && BoundsOf(at) is { } bounds ? (bounds.CenterX, bounds.CenterY) : (float.NaN, 0f);
        if (at != stop)
        {
            stop = at;
            drag.Over(at, float.IsNaN(x) ? 0f : x, y);
        }
        else if (!float.IsNaN(x)) drag.MoveTo(x, y);
    }

    private bool MoveTo(Element? element)
    {
        if (element == null) return false;
        if (element != focus.Focused) moveFocus(element);
        if (!IsActive || focus.Focused != element) return IsActive;
        stop = element;
        if (BoundsOf(element) is { } bounds) drag.Over(element, bounds.CenterX, bounds.CenterY);
        return true;
    }

    /// <summary>
    /// A place that only exists for drops cannot keep the focus: it goes to what is in the place now, or back to where
    /// the drag began. A listener that moved the focus itself has the last word.
    /// </summary>
    private void Settle(Element last)
    {
        stop = null;
        if (focus.Focused != null && focus.Focused != last) return;
        if (returnsToOrigin && origin != null && moveFocus(origin)) return;
        if (FocusRules.CanNavigateTo(focus.Focused)) return;
        if ((last.Subtree().FirstOrDefault(FocusRules.CanNavigateTo) ?? origin) is { } next) moveFocus(next);
    }

    private PageRect? BoundsOf(Element element)
    {
        if (paintOrder() is not { } order || element.GetBox() is not { } own) return null;
        BoxBounds.Collect(order, boxes);
        foreach (var (box, bounds) in boxes)
            if (box == own) return bounds;
        return null;
    }
}
