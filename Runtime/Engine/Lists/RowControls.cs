#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>The controls in a row that the keys can reach, judged by attributes alone, because a new row has no styles yet.</summary>
internal static class RowControls
{
    /// <summary>All of them in the order of the row.</summary>
    public static List<Element> Of(Element row) => [.. row.Subtree().Where(e => IsReachable(e, row))];

    /// <summary>True when the row has at least one.</summary>
    public static bool Any(Element row) => row.Subtree().Any(e => IsReachable(e, row));

    /// <summary>The control at a place in the row, or the last one when the row has fewer; null without any.</summary>
    public static Element? At(Element row, int place)
    {
        var controls = Of(row);
        return controls.Count > 0 ? controls[Math.Clamp(place, 0, controls.Count - 1)] : null;
    }

    private static bool IsReachable(Element element, Element row)
    {
        if (!FocusRules.IsFocusTarget(element) || element.HasAttribute("disabled") || FocusRules.TabIndexOf(element) < 0) return false;
        for (var at = element; at != null; at = at == row ? null : at.ParentElement)
            if (at.Hidden) return false;
        return true;
    }
}
