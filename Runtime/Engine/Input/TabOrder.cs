#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>The order in which the Tab key visits controls: a positive tabindex first, then the order of the page.</summary>
internal static class TabOrder
{
    /// <summary>The control after or before another one, from the start again at the end; null when there is none.</summary>
    public static Element? Next(Document document, Element? scope, Element? from, bool backwards, Func<Element, bool>? canReach = null)
    {
        canReach ??= FocusRules.CanNavigateTo;
        List<Element> order = [.. document.Elements.Where(e => canReach(e) && ModalScope.Allows(scope, e)).OrderBy(RankOf)];
        if (order.Count == 0) return null;
        int at = from == null ? -1 : order.IndexOf(from);
        if (at < 0) return backwards ? order[^1] : order[0];
        return order[(at + (backwards ? order.Count - 1 : 1)) % order.Count];
    }

    private static int RankOf(Element element) => FocusRules.TabIndexOf(element) is > 0 and { } index ? index : int.MaxValue;
}
