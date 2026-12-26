#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Finished vertical arrangement of one line: its height plus the baseline-relative y of every placed box.</summary>
internal sealed class LineVerticals
{
    private readonly IReadOnlyDictionary<LayoutBox, float> offsets;

    /// <summary>Zero-height arrangement for lines with nothing placed.</summary>
    public static LineVerticals Empty { get; } = new(0f, 0f, new Dictionary<LayoutBox, float>());

    /// <summary>Total line height.</summary>
    public float Height { get; private init; }

    /// <summary>Baseline of the container's own text.</summary>
    public float Baseline { get; private init; }

    /// <summary>Finite height/baseline with per-box offsets.</summary>
    internal LineVerticals(float height, float baseline, IReadOnlyDictionary<LayoutBox, float> offsets)
    {
        Height = BoxSizer.NonNegative(height);
        Baseline = BoxSizer.Finite(baseline);
        this.offsets = offsets;
    }

    /// <summary>Baseline y for the container plus inline boxes, margin-box top y for atomic boxes, the baseline for anything unplaced.</summary>
    public float Of(LayoutBox box)
    {
        if (offsets.TryGetValue(box, out float y)) return BoxSizer.Finite(y);
        return Baseline;
    }

    /// <summary>Arranges the items of one line; atomicBaselines holds the distance from margin-box top to baseline per atomic box.</summary>
    public static LineVerticals Compute(LayoutBox container, List<InlineItem> items, LayoutContext context,
        IReadOnlyDictionary<LayoutBox, float> atomicBaselines)
        => new LineVerticalsBuilder(container, items, context, atomicBaselines).Build();
}
