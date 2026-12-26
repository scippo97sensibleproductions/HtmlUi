#nullable enable
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Turns the in-flow children of a flex container into items with their base size and limits.</summary>
internal static class FlexItems
{
    /// <summary>The items by order, then by document position.</summary>
    public static List<FlexItem> Collect(LayoutBox container, in ContentSpace space, FlexAxes axes, IBoxLayout boxes)
    {
        float containingCross = axes.Cross.Pick(space.Width, space.Height);
        var items = new List<FlexItem>(container.ChildList.Count);
        bool ordered = false;
        foreach (var child in container.ChildList)
        {
            if (child.IsOutOfFlow) continue;
            boxes.ResolveEdges(child, space.Width);
            var sizing = new FlexItemSizing(child, container, space, axes, boxes);
            items.Add(new FlexItem(child)
            {
                Grow = BoxSizer.NonNegative(child.Style.FlexGrow),
                Shrink = BoxSizer.NonNegative(child.Style.FlexShrink),
                Base = sizing.Base,
                Min = sizing.Min,
                Max = sizing.Max,
                MainEdges = axes.Main.EdgesOf(child),
                Align = AlignOf(child, container),
                MainMargins = axes.MainMargins(child),
                CrossMargins = axes.CrossMargins(child),
                HasAutoCross = axes.Cross.Specified(child, containingCross) is null,
            });
            ordered |= child.Style.Order != 0;
        }
        return ordered ? [.. items.OrderBy(item => item.Box.Style.Order)] : items;
    }

    /// <summary>align-self with auto replaced by the container's align-items and normal by stretch.</summary>
    public static Align AlignOf(LayoutBox child, LayoutBox container)
    {
        var align = child.Style.AlignSelf == Align.Auto ? container.Style.AlignItems : child.Style.AlignSelf;
        return align is Align.Auto or Align.Normal ? Align.Stretch : align;
    }
}
