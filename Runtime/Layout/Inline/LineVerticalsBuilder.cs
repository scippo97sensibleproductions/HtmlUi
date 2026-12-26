#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Places boxes of one line into root, top, bottom groups, then hands the finished arrangement back.</summary>
internal sealed class LineVerticalsBuilder
{
    /// <summary>Items of the line to arrange.</summary>
    private readonly List<InlineItem> items;

    /// <summary>Layout context for font metrics.</summary>
    private readonly LayoutContext context;

    /// <summary>Margin-top-to-baseline per atomic box.</summary>
    private readonly IReadOnlyDictionary<LayoutBox, float> atomicBaselines;

    /// <summary>Placed boxes with their group-relative offsets.</summary>
    private readonly Dictionary<LayoutBox, Placement> placed = new();

    /// <summary>Font metrics per box, resolved once.</summary>
    private readonly Dictionary<LayoutBox, InlineFont> fonts = new();

    /// <summary>The baseline group every ordinary box belongs to.</summary>
    private readonly Group root = new(VerticalAlign.Baseline);

    /// <summary>Groups pinned to the line's top or bottom edge.</summary>
    private readonly List<Group> edgeGroups = [];

    /// <summary>Container font: the line's strut.</summary>
    private readonly InlineFont containerFont;

    internal LineVerticalsBuilder(LayoutBox container, List<InlineItem> items, LayoutContext context,
        IReadOnlyDictionary<LayoutBox, float> atomicBaselines)
    {
        this.items = items;
        this.context = context;
        this.atomicBaselines = atomicBaselines;
        containerFont = FontOf(container);
        root.Include(-containerFont.Above, containerFont.Below);
        placed[container] = new Placement(0f, root);
    }

    /// <summary>Places every box the items name, then resolves group origins into final y values.</summary>
    internal LineVerticals Build()
    {
        PlaceItems();
        float above = -root.Top, height = root.Height;
        foreach (var group in edgeGroups)
        {
            float missing = Math.Max(0f, group.Height - height);
            if (group.Edge == VerticalAlign.Bottom) above += missing;
            height += missing;
        }
        return new LineVerticals(height, above, FinalOffsets(above, height));
    }

    /// <summary>Group-relative offsets translated into line-relative y values.</summary>
    private Dictionary<LayoutBox, float> FinalOffsets(float above, float height)
    {
        var finals = new Dictionary<LayoutBox, float>(placed.Count);
        foreach (var entry in placed)
            finals[entry.Key] = BoxSizer.Finite(entry.Value.Offset + OriginOf(entry.Value.Group, above, height));
        return finals;
    }

    private static float OriginOf(Group group, float above, float height) => group.Edge switch
    {
        VerticalAlign.Top => -group.Top,
        VerticalAlign.Bottom => height - group.Bottom,
        _ => above,
    };

    /// <summary>Places owner/atomic boxes named by the items.</summary>
    private void PlaceItems()
    {
        foreach (var item in items)
        {
            switch (item.Kind)
            {
                case InlineItemKind.Text: Place(item.Owner, false); break;
                case InlineItemKind.Atomic: Place(item.Box, true); break;
                case InlineItemKind.Open:
                case InlineItemKind.Close:
                    if (InlineWidths.Edge(item) != 0f) Place(item.Box, false);
                    break;
                case InlineItemKind.Break: Place(item.Owner, false); break;
            }
        }
    }

    /// <summary>Places a box after the inline boxes around it, whose offsets it depends on.</summary>
    private void Place(LayoutBox? box, bool atomic)
    {
        if (box == null || placed.ContainsKey(box)) return;
        Place(box.Parent, false);
        var parent = ParentOf(box);
        if (atomic) PlaceAtomicBox(box, parent, box.Style.VerticalAlign);
        else PlaceInlineBox(box, parent, FontOf(box), box.Style.VerticalAlign);
    }

    /// <summary>Inline box offset by its alignment relative to the parent.</summary>
    private void PlaceInlineBox(LayoutBox box, ParentSpot parent, InlineFont font, VerticalAlign align)
    {
        float halfSpan = (font.Below - font.Above) / 2f;
        float middle = parent.Offset - parent.Font.XHeight / 2f - halfSpan;
        var (offset, group) = Resolve(align, parent, parent.Offset, middle);
        Store(box, offset, group, offset - font.Above, offset + font.Below);
    }

    /// <summary>Atomic box offset (margin-box top) by its alignment.</summary>
    private void PlaceAtomicBox(LayoutBox box, ParentSpot parent, VerticalAlign align)
    {
        float height = AtomicHeight(box);
        float middle = parent.Offset - parent.Font.XHeight / 2f - height / 2f;
        float baseline = parent.Offset - AtomicBaseline(box, height);
        var (offset, group) = Resolve(align, parent, baseline, middle);
        Store(box, offset, group, offset, offset + height);
    }

    /// <summary>Top and bottom start a fresh group at offset zero; every other alignment stays with the parent group.</summary>
    private (float Offset, Group Group) Resolve(VerticalAlign align, ParentSpot parent, float baselineOffset, float middleOffset)
        => align switch
        {
            VerticalAlign.Middle => (middleOffset, parent.Group),
            VerticalAlign.Top or VerticalAlign.Bottom => (0f, NewEdgeGroup(align)),
            _ => (baselineOffset, parent.Group),
        };

    /// <summary>Records a placement and grows its group's extent.</summary>
    private void Store(LayoutBox box, float offset, Group group, float extentTop, float extentBottom)
    {
        group.Include(BoxSizer.Finite(extentTop), BoxSizer.Finite(extentBottom));
        placed[box] = new Placement(BoxSizer.Finite(offset), group);
    }

    /// <summary>Placement of the parent box, or the container's strut when unplaced.</summary>
    private ParentSpot ParentOf(LayoutBox box)
    {
        if (box.Parent is { } parent && placed.TryGetValue(parent, out var spot))
            return new ParentSpot(spot.Offset, spot.Group, FontOf(parent));
        return new ParentSpot(0f, root, containerFont);
    }

    /// <summary>Opens a new top/bottom-pinned group.</summary>
    private Group NewEdgeGroup(VerticalAlign edge)
    {
        var group = new Group(edge);
        edgeGroups.Add(group);
        return group;
    }

    /// <summary>Margin-box height of an atomic box.</summary>
    private static float AtomicHeight(LayoutBox box)
    {
        float sum = BoxSizer.Finite(box.Margin.Top) + BoxSizer.NonNegative(box.Height) + BoxSizer.Finite(box.Margin.Bottom);
        return BoxSizer.Finite(sum);
    }

    /// <summary>Recorded baseline, or the bottom edge when none was recorded.</summary>
    private float AtomicBaseline(LayoutBox box, float height)
        => atomicBaselines.TryGetValue(box, out float baseline) ? BoxSizer.Finite(baseline) : height;

    /// <summary>Font metrics of a box, resolved once and cached.</summary>
    private InlineFont FontOf(LayoutBox box)
    {
        if (fonts.TryGetValue(box, out var font)) return font;
        font = InlineFont.Of(box.Style, context);
        fonts[box] = font;
        return font;
    }

    /// <summary>Boxes that keep their distances to each other. Edge says what the group as a whole is aligned to.</summary>
    private sealed class Group(VerticalAlign edge)
    {
        /// <summary>Alignment the group as a whole is pinned by.</summary>
        internal VerticalAlign Edge => edge;

        /// <summary>Smallest included extent top.</summary>
        internal float Top { get; private set; } = float.MaxValue;

        /// <summary>Largest included extent bottom.</summary>
        internal float Bottom { get; private set; } = float.MinValue;

        /// <summary>Total extent height.</summary>
        internal float Height => Bottom - Top;

        /// <summary>Grows the extent to cover a new box.</summary>
        internal void Include(float top, float bottom)
        {
            Top = Math.Min(Top, top);
            Bottom = Math.Max(Bottom, bottom);
        }
    }

    /// <summary>One placed box: offset from its group origin plus the group.</summary>
    private readonly struct Placement(float offset, Group group)
    {
        /// <summary>Offset within the group.</summary>
        internal float Offset { get; } = offset;

        /// <summary>Group the box belongs to.</summary>
        internal Group Group { get; } = group;
    }

    /// <summary>Everything a child needs from its placed parent.</summary>
    private readonly struct ParentSpot(float offset, Group group, InlineFont font)
    {
        /// <summary>Parent offset within its group.</summary>
        internal float Offset { get; } = offset;

        /// <summary>Parent's group.</summary>
        internal Group Group { get; } = group;

        /// <summary>Parent font metrics.</summary>
        internal InlineFont Font { get; } = font;
    }
}
