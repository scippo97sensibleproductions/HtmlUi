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

    /// <summary>
    /// The next control or null: data-nav-* attributes come first, then the nearest control in that direction. Without a
    /// focus it is the first control.
    /// </summary>
    public Element? Next(NavDirection direction)
    {
        CollectCandidates();
        if (focus.Focused is not { } from) return FirstCandidate();
        if (NavigationHints.TryGet(from, direction, out var hinted))
        {
            // "none" (null target) stops movement; a real hint that can no longer take focus falls back.
            if (hinted == null) return null;
            if (FocusRules.CanNavigateTo(hinted) && ModalScope.Allows(focus.Modal, hinted)) return hinted;
        }
        int start = candidates.FindIndex(box => box.Element == from);
        if (start < 0) return null;
        int next = SpatialNavigation.Nearest(candidateBounds[start], candidateBounds, direction);
        return next >= 0 ? candidates[next].Element : null;
    }

    /// <summary>Refreshes navigable controls with their page bounds, inside the modal scope.</summary>
    private void CollectCandidates()
    {
        candidates.Clear();
        candidateBounds.Clear();
        if (paintOrder() is not { } order) return;
        BoxBounds.Collect(order, boxes);
        foreach (var (box, rect) in boxes)
        {
            if (box.Element?.GetBox() != box || !FocusRules.CanNavigateTo(box.Element) || !ModalScope.Allows(focus.Modal, box.Element)) continue;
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
