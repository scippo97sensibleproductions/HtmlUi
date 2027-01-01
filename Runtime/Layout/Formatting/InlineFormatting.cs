#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Arranges text, inline boxes and atomic boxes in lines by running the stages of the Inline folder in order.</summary>
internal sealed class InlineFormatting : IFormattingContext
{
    /// <summary>Lines are placed top-down; the final height never changes them.</summary>
    public bool DependsOnFinalHeight => false;

    /// <summary>Min width is the widest unbreakable unit; max is the unwrapped width.</summary>
    public SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes)
    {
        var content = Prepare(box, 0f, boxes);
        var units = Split(content, boxes, atomic => boxes.Measure(atomic).Min, out var widths);
        float min = 0f;
        foreach (var unit in units) min = Math.Max(min, unit.Width - unit.TrailingSpace);

        float max = 0f;
        foreach (var line in LineBreaker.Break(Split(content, boxes, atomic => boxes.Measure(atomic).Max, out _, widths), float.PositiveInfinity))
            max = Math.Max(max, line.Width);
        return new(BoxSizer.NonNegative(min), BoxSizer.NonNegative(Math.Max(min, max)));
    }

    /// <summary>Breaks into lines, then places, aligns and bounds each line in order.</summary>
    public ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        float width = BoxSizer.NonNegative(space.Width);
        var content = Prepare(box, width, boxes);
        var baselines = LayoutAtomics(content, space, boxes);
        var lines = LineBreaker.Break(Split(content, boxes, atomic => atomic.Width, out var widths), width);

        var bounds = new InlineBoxBounds();
        var placer = new LinePlacer(content, widths, box, boxes.Context, bounds);
        float y = box.ContentY;
        float? first = null, last = null;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = CutsOverflow(box) ? EllipsisCutter.Cut(content, lines[i], widths, width, boxes.Context) : lines[i];
            HideCutBoxes(content, line);
            var items = content.Slice(line.Start, line.End);
            var verticals = LineVerticals.Compute(box, items, boxes.Context, baselines);
            var alignment = LineAlignment.Of(box.Style.TextAlign, box.Style.Direction == Direction.Rtl, line, i == lines.Count - 1, items, content.Text, width);
            placer.Place(line, items, verticals, alignment, y);
            first ??= y + verticals.Baseline;
            last = y + verticals.Baseline;
            y += verticals.Height;
        }
        bounds.Apply(box);
        return new(BoxSizer.NonNegative(y - box.ContentY), first, last, CollapsesThrough: lines.Count == 0 && !MarginCollapsing.IsolatesMargins(box));
    }

    /// <summary>Builds the flat item stream and clears stale fragments before measuring.</summary>
    private static InlineContent Prepare(LayoutBox container, float width, IBoxLayout boxes)
    {
        var content = InlineContentBuilder.Build(container);
        container.FragmentList.Clear();
        foreach (var item in content.Items)
        {
            if (item.Kind is InlineItemKind.Open or InlineItemKind.Atomic) boxes.ResolveEdges(item.Box, width);
            if (item.Kind == InlineItemKind.Open) item.Box.FragmentList.Clear();
            if (item.Kind != InlineItemKind.OutOfFlow) continue;
            (item.Box.StaticX, item.Box.StaticY) = (container.ContentX, container.ContentY);
            (item.Box.StaticAlignX, item.Box.StaticAlignY) = (0f, 0f);
        }
        return content;
    }

    /// <summary>Measures widths (atomics via the given measure) and splits into breakable units.</summary>
    private static List<InlineUnit> Split(InlineContent content, IBoxLayout boxes, Func<LayoutBox, float> atomicWidth, out InlineWidths widths, InlineWidths? reuseShape = null)
    {
        Func<LayoutBox, float> widthOf = box => atomicWidth(box) + box.Margin.Left + box.Margin.Right;
        widths = reuseShape?.WithAtomicWidths(widthOf) ?? new InlineWidths(content, boxes.Context, widthOf);
        return UnitSplitter.Split(content, BreakOpportunities.Find(content), widths);
    }

    /// <summary>Lays out atomic boxes (images, inline-blocks) and records their baselines.</summary>
    private static Dictionary<LayoutBox, float> LayoutAtomics(InlineContent content, in ContentSpace space, IBoxLayout boxes)
    {
        Dictionary<LayoutBox, float> baselines = [];
        foreach (var item in content.Items)
        {
            if (item.Kind != InlineItemKind.Atomic) continue;
            var result = boxes.Layout(item.Box, new LayoutInput(space.Width, space.Height, space.Width, WidthMode.ShrinkToFit));
            baselines[item.Box] = item.Box.Margin.Top + (BaselineOf(item.Box, result) ?? result.Height + item.Box.Margin.Bottom);
        }
        return baselines;
    }

    /// <summary>A box that clips has no baseline of its own and stands on its bottom margin edge.</summary>
    private static float? BaselineOf(LayoutBox atomic, in BoxResult result)
        => atomic.Style.OverflowY != Overflow.Visible ? null
            : atomic.Display is Display.InlineFlex or Display.InlineGrid ? result.FirstBaseline : result.LastBaseline;

    /// <summary>True when overflowing text is cut with an ellipsis instead of wrapping.</summary>
    private static bool CutsOverflow(LayoutBox box)
        => box.Style.TextOverflow == TextOverflow.Ellipsis && box.Style.OverflowX != Overflow.Visible;

    /// <summary>Collapses boxes the ellipsis cut away to zero size at the origin.</summary>
    private static void HideCutBoxes(InlineContent content, in InlineLine line)
    {
        for (int i = line.End.Item; i < line.FullEnd.Item; i++)
        {
            if (content.Items[i].Kind != InlineItemKind.Atomic) continue;
            var box = content.Items[i].Box;
            (box.X, box.Y, box.Width, box.Height) = (0f, 0f, 0f, 0f);
        }
    }
}
