#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>One column or row while its size is found. Min and Max are lengths in px or say which content decides.</summary>
internal sealed class GridTrack
{
    /// <summary>Resolves the size; percentages of an unknown (NaN) size count as auto.</summary>
    public GridTrack(GridTrackSize size, float available, float gapBefore)
    {
        Min = Used(size.Min, available);
        Max = Used(size.Max, available);
        Flex = size.Flex;
        GapBefore = gapBefore;
    }

    /// <summary>Smallest size.</summary>
    public Length Min { get; }

    /// <summary>Largest size; it means nothing on a flexible track.</summary>
    public Length Max { get; }

    /// <summary>Share of the free space; null for a track that is not flexible.</summary>
    public float? Flex { get; }

    /// <summary>Space between this track and the one before.</summary>
    public float GapBefore { get; set; }

    /// <summary>True for a track of auto-fit without items; it and its gap take no space.</summary>
    public bool IsCollapsed { get; init; }

    /// <summary>The size so far, and in the end the used size.</summary>
    public float Size { get; set; }

    /// <summary>How far the track may grow; infinite until the content has said something.</summary>
    public float Limit { get; set; }

    /// <summary>True while a limit that was infinite a moment ago may still grow with the max-content size.</summary>
    public bool LimitIsOpen { get; set; }

    /// <summary>What one item adds to the track.</summary>
    public float Share { get; set; }

    /// <summary>The largest share of a group of items, which is added once all of them were asked.</summary>
    public float Planned { get; set; }

    /// <summary>True when an item of the group had a say in this track.</summary>
    public bool IsTouched { get; set; }

    /// <summary>True for a flexible track that is larger than its share.</summary>
    public bool IsRigid { get; set; }

    /// <summary>From the start of the content box.</summary>
    public float Position { get; set; }

    /// <summary>True when the content decides how small the track may be.</summary>
    public bool HasContentMin => Min.Kind != LengthKind.Value;

    /// <summary>True when the content decides how large the track may be.</summary>
    public bool HasContentMax => Flex == null && Max.Kind != LengthKind.Value;

    private static Length Used(Length length, float available)
        => length.Kind != LengthKind.Value ? length
            : length.Percent != 0f && float.IsNaN(available) ? Length.Auto
            : Length.FromPx(BoxSizer.NonNegative(length.Resolve(available, 0f)));
}
