#nullable enable
using System.Collections.Generic;
using System.Collections.Immutable;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>All columns or all rows of a grid, written ones and added ones.</summary>
internal sealed class GridTracks
{
    private readonly List<GridTrack> tracks;

    /// <summary>Makes the tracks for items that have their places; a NaN available size is unknown.</summary>
    public GridTracks(LayoutBox container, BoxAxis axis, WrittenTracks written, (int Lead, int Count) counts, List<GridItem> items, float available)
    {
        Axis = axis;
        Available = available;
        Lead = counts.Lead;
        Written = written.Sizes.Count;
        tracks = new(counts.Count);
        var added = axis.Horizontal ? container.Style.GridAutoColumns : container.Style.GridAutoRows;
        float gap = axis.Gap(container.Style, available);
        UsesPercentages = (axis.Horizontal ? container.Style.ColumnGap : container.Style.RowGap).Percent != 0f;
        bool isFirst = true;
        for (int i = 0; i < counts.Count; i++)
        {
            int index = i - counts.Lead;
            bool collapsed = written.VanishesWhenEmpty(index) && !items.Exists(item => item.SpanOn(axis).Contains(i));
            var size = collapsed ? GridTrackSize.Of(Length.Zero) : SizeOf(index, written.Sizes, added);
            UsesPercentages |= size.Min.Percent != 0f || size.Max.Percent != 0f;
            tracks.Add(new GridTrack(size, available, collapsed || isFirst ? 0f : gap) { IsCollapsed = collapsed });
            isFirst &= collapsed;
        }
    }

    /// <summary>Whether these are columns or rows.</summary>
    public BoxAxis Axis { get; }

    /// <summary>The content size of the container along the axis; NaN when unknown.</summary>
    public float Available { get; }

    /// <summary>Tracks that were added before the written ones.</summary>
    public int Lead { get; }

    /// <summary>Number of written tracks.</summary>
    public int Written { get; }

    /// <summary>True when a track or gap depends on the size of the container.</summary>
    public bool UsesPercentages { get; }

    public IReadOnlyList<GridTrack> List => tracks;

    /// <summary>All tracks.</summary>
    public GridSpan All => new(0, tracks.Count);

    /// <summary>Size of neighbouring tracks with the gaps between them.</summary>
    public float SizeOf(GridSpan span)
    {
        float size = 0f;
        for (int i = span.Start; i < span.End; i++) size += tracks[i].Size + (i > span.Start ? tracks[i].GapBefore : 0f);
        return size;
    }

    /// <summary>Only the gaps between neighbouring tracks.</summary>
    public float GapsIn(GridSpan span)
    {
        float gaps = 0f;
        for (int i = span.Start + 1; i < span.End; i++) gaps += tracks[i].GapBefore;
        return gaps;
    }

    /// <summary>Puts the sized tracks one after another; free space goes where justify-content or align-content says.</summary>
    public void Place(Align distribution)
    {
        int count = 0;
        foreach (var track in tracks) count += track.IsCollapsed ? 0 : 1;
        float free = float.IsNaN(Available) ? 0f : Available - SizeOf(All);
        var space = SpaceDistribution.Of(distribution, free, count);
        float pen = space.Start;
        bool isFirst = true;
        foreach (var track in tracks)
        {
            if (!track.IsCollapsed && !isFirst) track.GapBefore += space.Between;
            isFirst &= track.IsCollapsed;
            pen += track.GapBefore;
            track.Position = pen;
            pen += track.Size;
        }
    }

    /// <summary>Written size, or the added sizes in turn; before the written tracks they count backwards.</summary>
    private static GridTrackSize SizeOf(int index, List<GridTrackSize> written, ImmutableArray<GridTrackSize> added)
    {
        if (index >= 0 && index < written.Count) return written[index];
        int turn = (index < 0 ? index : index - written.Count) % added.Length;
        return added[turn < 0 ? turn + added.Length : turn];
    }
}
