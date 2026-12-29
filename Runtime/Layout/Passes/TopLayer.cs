#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>Lays out the open lists of selects after the page itself. They take no room in it and no box around them limits them.</summary>
internal sealed class TopLayer(BoxTreeBuilder builder, IBoxLayout boxes)
{
    /// <summary>The boxes above the page. The boxes of the page are finished and stored on their elements.</summary>
    public IReadOnlyList<TopLayerBox> Build(Document document)
    {
        List<TopLayerBox>? found = null;
        foreach (var element in document.Elements)
        {
            if ((element.State & ElementState.Open) == 0 || element.GetBox() is not { } anchor) continue;
            if (builder.BuildPicker(element) is { } picker) (found ??= []).Add(Finish(element, picker, anchor));
        }
        return found ?? [];
    }

    /// <summary>The list is at least as wide as its select, unless its style has a width.</summary>
    private TopLayerBox Finish(Element select, LayoutBox picker, LayoutBox anchor)
    {
        float width = BoxSizer.NonNegative(boxes.Context.ViewportWidth), height = BoxSizer.NonNegative(boxes.Context.ViewportHeight);
        var input = new LayoutInput(width, height, width, WidthMode.ShrinkToFit);
        var size = boxes.Layout(picker, input);
        if (size.Width < anchor.Width && picker.Style.Width.IsAuto)
            boxes.Layout(picker, input with { ForcedWidth = BoxSizer.ClampWidth(picker, Math.Min(anchor.Width, width), width) });
        new PositionedBoxes(boxes).Apply(picker);
        new ScrollExtents().Apply(picker);
        select.SetPickerBox(picker);
        return new TopLayerBox(picker, anchor, width, height);
    }
}
