#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Arranges children by flexbox, running the stages of the Flex folder in the order of the specification.</summary>
internal sealed class FlexFormatting : IFormattingContext
{
    /// <summary>Cross sizes and line placement depend on the final container size.</summary>
    public bool DependsOnFinalHeight => true;

    /// <summary>Row containers sum item widths (min only when nowrap); column containers take the widest.</summary>
    public SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes)
    {
        var axes = FlexAxes.Of(box.Style);
        bool sums = axes.Main.Horizontal;
        float gap = axes.Main.Gap(box.Style, 0f), min = 0f, max = 0f;
        int count = 0;
        foreach (var child in box.ChildList)
        {
            if (child.IsOutOfFlow) continue;
            boxes.ResolveEdges(child, 0f);
            var range = boxes.Measure(child);
            float margins = child.Margin.Left + child.Margin.Right, between = count++ > 0 ? gap : 0f;
            max = sums ? max + between + range.Max + margins : Math.Max(max, range.Max + margins);
            min = sums && box.Style.FlexWrap == FlexWrap.NoWrap ? min + between + range.Min + margins : Math.Max(min, range.Min + margins);
        }
        return new(BoxSizer.NonNegative(min), BoxSizer.NonNegative(Math.Max(min, max)));
    }

    /// <summary>The flex algorithm: collect items, split lines, resolve lengths, place, then write boxes.</summary>
    public ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        var axes = FlexAxes.Of(box.Style);
        float mainSize = axes.Main.Pick(space.Width, space.Height), crossSize = axes.Cross.Pick(space.Width, space.Height);
        float gap = axes.Main.Gap(box.Style, mainSize);
        bool single = box.Style.FlexWrap == FlexWrap.NoWrap;

        var lines = SplitLines(FlexItems.Collect(box, space, axes, boxes), single ? float.NaN : mainSize, gap);
        foreach (var line in lines)
        {
            FlexibleLengths.Resolve(line.Items, mainSize, gap);
            foreach (var item in line.Items)
                if (!(single && item.Stretches && !float.IsNaN(crossSize))) MeasureCross(item, space, axes, boxes);
        }
        if (float.IsNaN(mainSize)) mainSize = LongestLine(lines, gap);

        crossSize = CrossAxisLines.Arrange(lines, crossSize, axes.Cross.Gap(box.Style, crossSize), box.Style.AlignContent, single);
        foreach (var line in lines)
        {
            MainAxisPlacement.Place(line.Items, mainSize, gap, box.Style.JustifyContent);
            foreach (var item in line.Items) FinishSize(item, line, space, axes, boxes);
            CrossAxisPlacement.Place(line);
            foreach (var item in line.Items) Write(item, line, box, axes, mainSize, crossSize);
        }
        PlaceOutOfFlow(box, axes, mainSize, crossSize);

        var first = lines.Count > 0 ? lines[0].Items : [];
        return new(axes.Main.Horizontal ? crossSize : mainSize, BaselineOf(first), BaselineOf(lines.Count > 0 ? lines[^1].Items : []));
    }

    /// <summary>Breaks items into lines by hypothetical outer size; NaN main size means one line.</summary>
    private static List<FlexLine> SplitLines(List<FlexItem> items, float mainSize, float gap)
    {
        List<FlexLine> lines = [];
        float pen = 0f;
        foreach (var item in items)
        {
            float outer = item.Hypothetical + item.MainMargins.Sum;
            // The tolerance keeps a line whole whose container was sized to fit exactly.
            if (lines.Count == 0 || pen + gap + outer > mainSize + 0.01f)
            {
                lines.Add(new FlexLine([item]));
                pen = outer;
            }
            else
            {
                lines[^1].Items.Add(item);
                pen += gap + outer;
            }
        }
        return lines;
    }

    /// <summary>Longest resolved line, used when the container's main size is indefinite.</summary>
    private static float LongestLine(List<FlexLine> lines, float gap)
    {
        float longest = 0f;
        foreach (var line in lines)
        {
            float length = gap * (line.Items.Count - 1);
            foreach (var item in line.Items) length += item.OuterMain;
            longest = Math.Max(longest, length);
        }
        return longest;
    }

    /// <summary>Probes the cross size at the resolved main size, and the baseline for sharing.</summary>
    private static void MeasureCross(FlexItem item, in ContentSpace space, FlexAxes axes, IBoxLayout boxes)
    {
        var result = boxes.Probe(item.Box, axes.InputFor(space, item.Main));
        item.Cross = axes.Cross.SizeOf(result);
        // Only a horizontal line has baselines that items can share; elsewhere the end edge stands in.
        float baseline = axes.Main.Horizontal ? result.FirstBaseline ?? item.Cross : item.Cross;
        item.Baseline = axes.CrossReversed ? item.Cross - baseline : baseline;
    }

    /// <summary>Final layout of one item at its resolved sizes (stretched cross when applicable).</summary>
    private static void FinishSize(FlexItem item, FlexLine line, in ContentSpace space, FlexAxes axes, IBoxLayout boxes)
    {
        float? cross = item.Stretches
            ? axes.Cross.Clamp(item.Box, CrossAxisPlacement.StretchedSize(item, line), axes.Cross.Pick(space.Width, space.Height))
            : null;
        var result = boxes.Layout(item.Box, axes.InputFor(space, item.Main, cross));
        item.Cross = axes.Cross.SizeOf(result);
        item.TextBaseline = result.FirstBaseline;
    }

    /// <summary>Turns positions along the container's directions into X and Y.</summary>
    private static void Write(FlexItem item, FlexLine line, LayoutBox container, FlexAxes axes, float mainSize, float crossSize)
    {
        float cross = line.CrossPosition + item.CrossPosition;
        WriteAxis(axes.Main, axes.MainReversed, item.MainPosition, item.Main, mainSize, item.MainMargins, item.Box, container);
        WriteAxis(axes.Cross, axes.CrossReversed, cross, item.Cross, crossSize, item.CrossMargins, item.Box, container);
    }

    /// <summary>Writes one axis position and margins, mirroring for reversed directions.</summary>
    private static void WriteAxis(BoxAxis axis, bool reversed, float position, float size, float available, FlexMargins margins, LayoutBox box, LayoutBox container)
    {
        axis.SetPosition(box, axis.ContentStart(container) + (reversed ? available - position - size : position));
        if (reversed) axis.SetMargins(box, margins.End, margins.Start);
        else axis.SetMargins(box, margins.Start, margins.End);
    }

    /// <summary>An out-of-flow child stands where it would as the only item, which its own size decides later.</summary>
    private static void PlaceOutOfFlow(LayoutBox container, FlexAxes axes, float mainSize, float crossSize)
    {
        foreach (var child in container.ChildList)
        {
            if (!child.IsOutOfFlow) continue;
            float main = Fraction(container.Style.JustifyContent, axes.MainReversed);
            float cross = Fraction(FlexItems.AlignOf(child, container), axes.CrossReversed);
            child.StaticAlignX = axes.Main.Pick(main, cross);
            child.StaticAlignY = axes.Main.Pick(cross, main);
            child.StaticX = container.ContentX + child.StaticAlignX * axes.Main.Pick(mainSize, crossSize);
            child.StaticY = container.ContentY + child.StaticAlignY * axes.Main.Pick(crossSize, mainSize);
        }
    }

    /// <summary>Static-position fraction of an alignment keyword (space-* centres for a lone box).</summary>
    private static float Fraction(Align align, bool reversed)
    {
        float fraction = align switch
        {
            Align.Center or Align.SpaceAround or Align.SpaceEvenly => 0.5f,
            Align.End => 1f,
            _ => 0f,
        };
        return reversed ? 1f - fraction : fraction;
    }

    /// <summary>First baseline of a line (first baseline-sharing item, else the first item).</summary>
    private static float? BaselineOf(List<FlexItem> items)
    {
        if (items.Count == 0) return null;
        var item = items.Find(i => i.SharesBaseline) ?? items[0];
        return item.Box.FlowY + (item.TextBaseline ?? item.Box.Height);
    }
}
