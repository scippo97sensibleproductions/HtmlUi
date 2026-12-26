#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>Lays out one box: its own size by UsedSize, its content by the formatting context that fits it.</summary>
internal sealed class BoxLayout(LayoutContext context) : IBoxLayout
{
    /// <summary>Layout inputs shared by the whole run.</summary>
    public LayoutContext Context => context;

    /// <summary>Resolves border/padding/margin of a box against a containing width.</summary>
    public void ResolveEdges(LayoutBox box, float containingWidth)
    {
        BoxSizer.ResolveEdges(box, containingWidth);
        BoxSizer.ResolveMargins(box, containingWidth);
    }

    public SizeRange Measure(LayoutBox box) => WithUnknownWidth(box, static (b, self) => UsedSize.Range(b, self.ContentRange(b)));

    public SizeRange MeasureContent(LayoutBox box) => WithUnknownWidth(box, static (b, self) => self.ContentRange(b));

    /// <summary>Returns a cached result for this input when one exists, else lays out.</summary>
    public BoxResult Probe(LayoutBox box, in LayoutInput input)
        => CacheOf(box).TryGetAny(input, out var known) ? known : Layout(box, input);

    /// <summary>Full layout of one box, reusing the cache only for the exact current input.</summary>
    public BoxResult Layout(LayoutBox box, in LayoutInput input)
    {
        if (CacheOf(box).TryGetCurrent(input, out var known))
        {
            ResolveEdges(box, input.ContainingWidth); // Measuring the parent may have changed them.
            (box.Width, box.Height) = (known.Width, known.Height);
            return known;
        }
        var result = Run(box, input);
        box.Cache.Store(input, result);
        return result;
    }

    /// <summary>What is known about a box, which also depends on its place in the parent.</summary>
    private static LayoutCache CacheOf(LayoutBox box)
    {
        box.Cache.UseFor(box.Display, box.Parent?.IsFlexContainer == true);
        return box.Cache;
    }

    /// <summary>Uncached layout: width, content, possibly a second pass when the clamped height matters.</summary>
    private BoxResult Run(LayoutBox box, in LayoutInput input)
    {
        ResolveEdges(box, input.ContainingWidth);
        box.Width = UsedSize.Width(box, input, this);
        float? height = UsedSize.Height(box, input, box.Width);
        var content = LayoutContent(box, height);
        if (height is null)
        {
            float natural = content.Height + box.EdgesY;
            height = input.IgnoreOwnHeight ? natural : BoxSizer.ClampHeight(box, natural, input.ContainingHeight);
            if (height != natural)
            {
                if (FormattingContexts.For(box).DependsOnFinalHeight) content = LayoutContent(box, height);
                content = content with { BottomMargin = default };
            }
        }
        else content = content with { BottomMargin = default };
        box.Height = BoxSizer.NonNegative(height.Value);
        content = ButtonContent.Centre(box, content, box.Height);
        return new(box.Width, box.Height, content.FirstBaseline, content.LastBaseline,
            MarginStrut.Of(box.Margin.Top).Join(content.TopMargin),
            MarginStrut.Of(box.Margin.Bottom).Join(content.BottomMargin),
            content.CollapsesThrough && box.Height == 0f);
    }

    /// <summary>Content layout in the box's content space; replaced boxes have none.</summary>
    private ContentResult LayoutContent(LayoutBox box, float? height)
    {
        if (box.Replaced != null) return default;
        var space = new ContentSpace(Math.Max(0f, box.Width - box.EdgesX), height is { } h ? Math.Max(0f, h - box.EdgesY) : float.NaN);
        return FormattingContexts.For(box).LayoutContent(box, space, this);
    }

    /// <summary>Cached content intrinsic range, edges included.</summary>
    private SizeRange ContentRange(LayoutBox box)
    {
        if (CacheOf(box).Content is { } known) return known;
        var content = (box.Replaced?.Width ?? box.FieldWidth) is { } natural ? new(natural, natural) : FormattingContexts.For(box).MeasureContent(box, this);
        var range = new SizeRange(BoxSizer.NonNegative(content.Min + box.EdgesX), BoxSizer.NonNegative(content.Max + box.EdgesX));
        box.Cache.Content = range;
        return range;
    }

    /// <summary>Intrinsic sizes are independent of the containing width: percentages in edges count as 0 while measuring.</summary>
    private SizeRange WithUnknownWidth(LayoutBox box, Func<LayoutBox, BoxLayout, SizeRange> measure)
    {
        var (border, padding, margin) = (box.Border, box.Padding, box.Margin);
        ResolveEdges(box, 0f);
        var range = measure(box, this);
        (box.Border, box.Padding, box.Margin) = (border, padding, margin);
        return range;
    }
}
