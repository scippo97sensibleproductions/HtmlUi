#nullable enable
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Turns the in-flow children of a grid into items.</summary>
internal static class GridItems
{
    /// <summary>The items by order, then by document position.</summary>
    public static List<GridItem> Collect(LayoutBox container)
    {
        var items = new List<GridItem>(container.ChildList.Count);
        bool ordered = false;
        foreach (var child in container.ChildList)
        {
            if (child.IsOutOfFlow) continue;
            items.Add(new GridItem(child, JustifyOf(child, container), AlignOf(child, container)));
            ordered |= child.Style.Order != 0;
        }
        return ordered ? [.. items.OrderBy(static item => item.Box.Style.Order)] : items;
    }

    /// <summary>justify-self with auto replaced by the container's justify-items.</summary>
    public static Align JustifyOf(LayoutBox child, LayoutBox container)
        => child.Style.JustifySelf == Align.Auto ? container.Style.JustifyItems : child.Style.JustifySelf;

    /// <summary>align-self with auto replaced by the container's align-items.</summary>
    public static Align AlignOf(LayoutBox child, LayoutBox container)
        => child.Style.AlignSelf == Align.Auto ? container.Style.AlignItems : child.Style.AlignSelf;
}
