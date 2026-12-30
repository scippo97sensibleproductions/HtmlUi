#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Which boxes out-of-flow descendants are positioned against.</summary>
public static class ContainingBlockRules
{
    /// <summary>True when the box holds absolutely positioned descendants.</summary>
    public static bool ForAbsolute(LayoutBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        return box.Style.Position != Position.Static || ForFixed(box);
    }

    /// <summary>True when the box holds even fixed descendants, as a transformed box does.</summary>
    public static bool ForFixed(LayoutBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        return box.Style.HasTransform;
    }
}
