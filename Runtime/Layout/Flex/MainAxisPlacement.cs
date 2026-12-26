#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Places the items of a line along the main axis by auto margins or justify-content.</summary>
internal static class MainAxisPlacement
{
    /// <summary>Sets MainPosition and the auto parts of MainMargins; mainSize is definite.</summary>
    public static void Place(List<FlexItem> items, float mainSize, float gap, Align justify)
    {
        float free = mainSize - gap * (items.Count - 1);
        int autoMargins = 0;
        foreach (var item in items)
        {
            free -= item.OuterMain;
            autoMargins += item.MainMargins.AutoCount;
        }
        if (autoMargins > 0 && free > 0f)
        {
            foreach (var item in items) item.MainMargins = item.MainMargins.WithAuto(free / autoMargins);
            free = 0f;
        }
        var space = SpaceDistribution.Of(justify, free, items.Count);
        float pen = space.Start;
        foreach (var item in items)
        {
            item.MainPosition = pen + item.MainMargins.Start;
            pen += item.OuterMain + gap + space.Between;
        }
    }
}
