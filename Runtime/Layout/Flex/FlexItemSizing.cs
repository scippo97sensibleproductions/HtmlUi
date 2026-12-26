#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Computes the border-box main size limits of one flex item from its style and content.</summary>
internal sealed class FlexItemSizing
{
    private readonly LayoutBox child;
    private readonly LayoutBox container;
    private readonly ContentSpace space;
    private readonly FlexAxes axes;
    private readonly IBoxLayout boxes;
    private readonly float containingMain;
    private readonly float containingCross;
    private float? contentSize;

    /// <summary>Computes Max, Base and Min for one item; the content size is measured lazily, at most once.</summary>
    public FlexItemSizing(LayoutBox child, LayoutBox container, in ContentSpace space, FlexAxes axes, IBoxLayout boxes)
    {
        this.child = child;
        this.container = container;
        this.space = space;
        this.axes = axes;
        this.boxes = boxes;
        containingMain = axes.Main.Pick(space.Width, space.Height);
        containingCross = axes.Cross.Pick(space.Width, space.Height);
        Max = axes.Main.Clamp(child, BoxSizer.MaxSize, containingMain);
        Base = ComputeBase();
        Min = ComputeMin();
    }

    /// <summary>Flex base size before Min and Max limit it.</summary>
    public float Base { get; }

    /// <summary>Minimum main size the item accepts.</summary>
    public float Min { get; }

    /// <summary>Maximum main size the item accepts.</summary>
    public float Max { get; }

    /// <summary>Content main size, measured at most once because probing a subtree can be costly.</summary>
    public float ContentSize => contentSize ??= ComputeContentSize();

    /// <summary>True when the cross size is automatic (so it may stretch).</summary>
    private bool HasAutoCross => axes.Cross.Specified(child, containingCross) is null;

    /// <summary>Content main size: probed for column/replaced items, measured otherwise (min/max per width kind).</summary>
    private float ComputeContentSize()
    {
        if (!axes.Main.Horizontal)
            return boxes.Probe(child, axes.InputFor(space, null, StretchedCross(), ignoreOwnHeight: true)).Height;
        if (UsesContentWidth())
            return boxes.Probe(child, axes.InputFor(space, null)).Width;
        SizeRange content = boxes.MeasureContent(child);
        return child.Style.Width.Kind == LengthKind.MinContent ? content.Min : content.Max;
    }

    /// <summary>Cross size a stretching item takes in a single-line container, for measuring its content.</summary>
    private float? StretchedCross()
    {
        if (container.Style.FlexWrap != FlexWrap.NoWrap || float.IsNaN(containingCross)) return null;
        if (FlexItems.AlignOf(child, container) != Align.Stretch || !HasAutoCross) return null;
        var margins = axes.CrossMargins(child);
        if (margins.AutoCount > 0) return null;
        return axes.Cross.Clamp(child, Math.Max(0f, containingCross - margins.Sum), containingCross);
    }

    /// <summary>True when the main size must be probed instead of measured (replaced, or ratio with fixed cross).</summary>
    private bool UsesContentWidth()
        => child.Replaced != null || (SizeRatio.Of(child) is not null && !HasAutoCross);

    /// <summary>flex-basis handling: auto falls back to the main size or content; explicit converts to border-box.</summary>
    private float ComputeBase()
    {
        Length basis = child.Style.FlexBasis;
        if (basis.Kind == LengthKind.Auto)
            return axes.Main.Specified(child, containingMain) ?? ContentSize;
        if (basis.Kind != LengthKind.Value || (basis.Percent != 0f && float.IsNaN(containingMain)))
            return ContentSize;
        float size = BoxSizer.NonNegative(basis.Resolve(float.IsNaN(containingMain) ? 0f : containingMain, 0f));
        float edges = axes.Main.EdgesOf(child);
        return child.Style.BoxSizing == BoxSizing.BorderBox ? Math.Max(size, edges) : size + edges;
    }

    /// <summary>Automatic minimum: explicit min, zero unless clipped, else the content minimum.</summary>
    private float ComputeMin()
    {
        float edges = axes.Main.EdgesOf(child);
        Length min = axes.Main.MinOf(child.Style);
        if (min.Kind == LengthKind.Value)
            return Math.Max(axes.Main.Clamp(child, 0f, containingMain), edges);
        if (min.Kind == LengthKind.Auto && axes.Main.OverflowOf(child.Style) != Overflow.Visible)
            return edges;
        float automatic = Math.Min(ContentMinimum(), Max);
        if (axes.Main.Specified(child, containingMain) is float specified)
            automatic = Math.Min(automatic, specified);
        return Math.Max(automatic, edges);
    }

    /// <summary>Smallest content size: measured minimum, or the probed content size.</summary>
    private float ContentMinimum()
        => axes.Main.Horizontal && !UsesContentWidth() ? boxes.MeasureContent(child).Min : ContentSize;
}
