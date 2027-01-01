#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>Finds the control that the arrow keys or the stick lead to.</summary>
internal sealed class FocusNavigator(Document document, FocusController focus, Func<PaintOrder?> paintOrder)
{
    private readonly List<(LayoutBox Box, PageRect Bounds)> boxes = [];
    private readonly List<LayoutBox> candidates = [];
    private readonly List<PageRect> candidateBounds = [];
    private readonly List<LayoutBox> insideList = [];
    private readonly List<PageRect> insidePlaces = [];

    /// <summary>
    /// The next control or null: data-nav-* attributes come first, then the nearest control in that direction. Without a
    /// focus it is the first control. A drag passes its own rule for what can be reached.
    /// </summary>
    public Element? Next(NavDirection direction, Func<Element, bool>? canReach = null)
    {
        canReach ??= FocusRules.CanNavigateTo;
        CollectCandidates(canReach);
        if (focus.Focused is not { } from) return FirstCandidate();
        if (NavigationHints.TryGet(from, direction, out var hinted))
        {
            // "none" (null target) stops movement; a real hint that can no longer take focus falls back.
            if (hinted == null) return null;
            if (canReach(hinted) && ModalScope.Allows(focus.Modal, hinted)) return hinted;
        }
        int start = candidates.FindIndex(box => box.Element == from);
        if (start < 0) return null;
        return NextInList(from, candidateBounds[start], direction) ?? Nearest(candidateBounds[start], direction);
    }

    private Element? Nearest(PageRect from, NavDirection direction)
        => SpatialNavigation.Nearest(from, candidateBounds, direction) is >= 0 and var next ? candidates[next].Element : null;

    /// <summary>
    /// Up and down go through all rows of a list before they leave it. Rows that are scrolled out of view lie at the
    /// same place as what is above or below the list, so distance alone cannot tell.
    /// </summary>
    private Element? NextInList(Element from, PageRect bounds, NavDirection direction)
    {
        if (direction is not (NavDirection.Up or NavDirection.Down)) return null;
        for (var list = PageLists.ContainerAround(from); list != null; list = PageLists.ContainerAround(list))
        {
            insideList.Clear();
            insidePlaces.Clear();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Element?.Closest(at => at == list) == null) continue;
                insideList.Add(candidates[i]);
                insidePlaces.Add(candidateBounds[i]);
            }
            if (SpatialNavigation.Nearest(bounds, insidePlaces, direction) is >= 0 and var next) return insideList[next].Element;
        }
        return null;
    }

    /// <summary>Refreshes navigable controls with their page bounds, inside the modal scope.</summary>
    private void CollectCandidates(Func<Element, bool> canReach)
    {
        candidates.Clear();
        candidateBounds.Clear();
        if (paintOrder() is not { } order) return;
        BoxBounds.Collect(order, boxes);
        foreach (var (box, rect) in boxes)
        {
            if (box.Element is not { } element || element.GetBox() != box) continue;
            // The way starts at the focus, also where the arrows alone could not lead.
            if (!canReach(element) && element != focus.Focused || !ModalScope.Allows(focus.Modal, element)) continue;
            candidates.Add(box);
            candidateBounds.Add(rect);
        }
    }

    /// <summary>The first one in reading order; paint order can differ.</summary>
    private Element? FirstCandidate()
    {
        var reachable = new HashSet<LayoutBox>(candidates);
        foreach (var element in document.Elements)
            if (element.GetBox() is { } box && reachable.Contains(box)) return element;
        return null;
    }
}
