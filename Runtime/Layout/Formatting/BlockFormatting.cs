#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>Block formatting: children stacked vertically with adjoining margins collapsed.</summary>
internal sealed class BlockFormatting : IFormattingContext
{
    /// <summary>Block stacking never needs the final height to place children.</summary>
    public bool DependsOnFinalHeight => false;

    /// <summary>Widest child (plus margins) bounds both min and max width.</summary>
    public SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes)
    {
        float min = 0f;
        float max = 0f;
        foreach (LayoutBox child in box.ChildList)
        {
            if (child.IsOutOfFlow) continue;
            boxes.ResolveEdges(child, 0f);
            SizeRange range = boxes.Measure(child);
            float extra = child.Margin.Left + child.Margin.Right;
            min = Math.Max(min, BoxSizer.NonNegative(range.Min + extra));
            max = Math.Max(max, BoxSizer.NonNegative(range.Max + extra));
        }
        return new SizeRange(min, Math.Max(min, max));
    }

    /// <summary>Stacks children one by one, collapsing adjoining margins.</summary>
    public ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        var flow = new BlockFlow(box, space, boxes);
        foreach (LayoutBox child in box.ChildList) flow.Place(child);
        return flow.Finish();
    }
}
