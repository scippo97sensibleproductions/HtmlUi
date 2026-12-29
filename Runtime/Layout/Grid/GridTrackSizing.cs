#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Finds the sizes of all columns or all rows, in the steps of CSS Grid 12.3.</summary>
internal sealed class GridTrackSizing(GridTracks tracks, List<GridItem> items, GridContributions needs, GridConstraint constraint)
{
    /// <summary>Sets Size of every track; auto tracks take what is left over when the distribution says so.</summary>
    public void Run(Align distribution)
    {
        foreach (var track in tracks.List)
        {
            track.Size = track.HasContentMin ? 0f : track.Min.Px;
            track.Limit = track.HasContentMax || track.Flex != null ? float.PositiveInfinity : Math.Max(track.Size, track.Max.Px);
        }
        new ContentTracks(tracks, needs, constraint).Resolve(items);
        foreach (var track in tracks.List)
            if (float.IsInfinity(track.Limit)) track.Limit = track.Size;

        GrowToLimits();
        GrowFlexible();
        if (distribution is Align.Normal or Align.Stretch) StretchAuto();
    }

    /// <summary>Content size of the container that is still free; NaN when the container follows the tracks.</summary>
    private float Free => tracks.Available - tracks.SizeOf(tracks.All);

    private void GrowToLimits()
    {
        if (constraint == GridConstraint.MinContent) return;
        if (float.IsNaN(tracks.Available))
        {
            foreach (var track in tracks.List) track.Size = track.Limit;
            return;
        }
        SpaceSharing.UpToRoom(Free, [.. tracks.List], static track => track.Limit - track.Size);
        TakeShares();
    }

    /// <summary>Gives the tracks in fr the rest, or without a known size as much as their content asks for.</summary>
    private void GrowFlexible()
    {
        if (constraint == GridConstraint.MinContent) return;
        float fraction = 0f;
        if (!float.IsNaN(tracks.Available))
        {
            if (Free <= 0f) return;
            fraction = FractionOf(tracks.All, tracks.Available);
        }
        else
        {
            foreach (var track in tracks.List)
                if (track.Flex is { } flex) fraction = Math.Max(fraction, track.Size / Math.Max(1f, flex));
            foreach (var item in items)
                if (HasFlexible(item.SpanOn(tracks.Axis))) fraction = Math.Max(fraction, FractionOf(item.SpanOn(tracks.Axis), needs.MaxContent(item)));
        }
        foreach (var track in tracks.List)
            if (track.Flex is { } flex) track.Size = Math.Max(track.Size, BoxSizer.Finite(fraction * flex));
    }

    private bool HasFlexible(GridSpan span)
    {
        for (int i = span.Start; i < span.End; i++)
            if (tracks.List[i].Flex != null) return true;
        return false;
    }

    /// <summary>The size of 1fr that fills the space. A track that is larger than its share keeps its size and leaves less to the others.</summary>
    private float FractionOf(GridSpan span, float space)
    {
        for (int i = span.Start; i < span.End; i++) tracks.List[i].IsRigid = tracks.List[i].Flex == null;
        space -= tracks.GapsIn(span);
        while (true)
        {
            float left = space, factors = 0f;
            for (int i = span.Start; i < span.End; i++)
            {
                var track = tracks.List[i];
                if (track.IsRigid) left -= track.Size;
                else factors += track.Flex ?? 0f;
            }
            // Factors that sum up to less than 1 ask for only that part of the space.
            float fraction = Math.Max(0f, left) / Math.Max(1f, factors);
            bool isDone = true;
            for (int i = span.Start; i < span.End; i++)
            {
                var track = tracks.List[i];
                if (track.IsRigid || track.Size <= fraction * (track.Flex ?? 0f) + SpaceSharing.Noise) continue;
                track.IsRigid = true;
                isDone = false;
            }
            if (isDone) return fraction;
        }
    }

    private void StretchAuto()
    {
        if (float.IsNaN(tracks.Available) || !(Free > 0f)) return;
        List<GridTrack> auto = [];
        foreach (var track in tracks.List)
            if (track.Flex == null && track.Max.IsAuto) auto.Add(track);
        if (auto.Count == 0) return;
        SpaceSharing.Evenly(Free, auto);
        TakeShares();
    }

    private void TakeShares()
    {
        foreach (var track in tracks.List)
        {
            track.Size += track.Share;
            track.Share = 0f;
        }
    }
}
