#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Grows tracks until the items fit that they are sized by (CSS Grid 12.5).</summary>
internal sealed class ContentTracks(GridTracks tracks, GridContributions needs, GridConstraint constraint)
{
    // Used again for every item, so that large grids do not allocate for each of them.
    private readonly List<GridTrack> affected = [];
    private readonly List<GridTrack> preferred = [];

    /// <summary>Items in few tracks come first: the others only add what is still missing. Flexible tracks come last.</summary>
    public void Resolve(List<GridItem> items)
    {
        if (!HasContentTracks()) return;
        var groups = new SortedDictionary<int, List<GridItem>>();
        List<GridItem> flexible = [];
        foreach (var item in items)
        {
            var span = item.SpanOn(tracks.Axis);
            if (Crosses(span, static track => track.Flex != null)) flexible.Add(item);
            else if (!Crosses(span, static track => track.HasContentMin || track.HasContentMax)) continue;
            else if (groups.TryGetValue(span.Length, out var group)) group.Add(item);
            else groups.Add(span.Length, [item]);
        }
        foreach (var group in groups.Values) Fit(group, flexible: false);
        if (flexible.Count > 0) Fit(flexible, flexible: true);
    }

    private bool HasContentTracks()
    {
        foreach (var track in tracks.List)
            if (track.HasContentMin || track.HasContentMax) return true;
        return false;
    }

    private bool Crosses(GridSpan span, Func<GridTrack, bool> condition)
    {
        for (int i = span.Start; i < span.End; i++)
            if (condition(tracks.List[i])) return true;
        return false;
    }

    /// <summary>The smallest sizes from the weakest need to the strongest, then the limits in the same way.</summary>
    private void Fit(List<GridItem> group, bool flexible)
    {
        bool measuring = constraint != GridConstraint.None, widest = constraint == GridConstraint.MaxContent;
        GrowSizes(group, flexible, static t => t.HasContentMin,
            item => measuring ? Limited(item, needs.MinContent(item)) : needs.Minimum(item, tracks), static t => t.HasContentMax);
        GrowSizes(group, flexible, static t => t.Min.Kind is LengthKind.MinContent or LengthKind.MaxContent,
            needs.MinContent, static t => t.HasContentMax);
        GrowSizes(group, flexible, t => t.Min.Kind == LengthKind.MaxContent || (widest && t.Min.IsAuto),
            item => widest ? Limited(item, needs.MaxContent(item)) : needs.MaxContent(item), static t => t.HasContentMax && t.Max.Kind != LengthKind.MinContent);
        foreach (var track in tracks.List) track.Limit = Math.Max(track.Limit, track.Size);
        if (flexible) return;
        GrowLimits(group, static t => t.HasContentMax, needs.MinContent, staysOpen: true);
        GrowLimits(group, static t => t.HasContentMax && t.Max.Kind != LengthKind.MinContent, needs.MaxContent, staysOpen: false);
    }

    /// <summary>A need that does not ask for more than tracks of a fixed largest size can give.</summary>
    private float Limited(GridItem item, float need) => Math.Max(needs.Minimum(item, tracks), Math.Min(need, needs.FixedLimit(item, tracks)));

    /// <summary>Raises Size of the tracks under each item; space beyond all limits goes to the preferred ones.</summary>
    private void GrowSizes(List<GridItem> group, bool flexible, Func<GridTrack, bool> takesPart, Func<GridItem, float> need, Func<GridTrack, bool> isPreferred)
    {
        foreach (var item in group)
        {
            var span = item.SpanOn(tracks.Axis);
            if (!Collect(span, flexible, takesPart, isPreferred)) continue;
            float missing = need(item) - tracks.SizeOf(span);
            if (missing <= 0f) continue;
            if (flexible) SpaceSharing.ByFlex(missing, affected);
            else
            {
                float left = SpaceSharing.UpToRoom(missing, affected, static t => t.Limit - t.Size);
                if (left > 0f) SpaceSharing.Evenly(left, preferred.Count > 0 ? preferred : affected);
            }
            Plan();
        }
        foreach (var track in tracks.List)
        {
            track.Size += track.Planned;
            track.Planned = 0f;
        }
    }

    /// <summary>Raises Limit of the tracks under each item; a limit that was infinite becomes finite.</summary>
    private void GrowLimits(List<GridItem> group, Func<GridTrack, bool> takesPart, Func<GridItem, float> need, bool staysOpen)
    {
        foreach (var item in group)
        {
            var span = item.SpanOn(tracks.Axis);
            if (!Collect(span, false, takesPart, takesPart)) continue;
            foreach (var track in affected) track.IsTouched = true;
            float missing = need(item) - tracks.GapsIn(span);
            for (int i = span.Start; i < span.End; i++) missing -= LimitSoFar(tracks.List[i]);
            if (missing <= 0f) continue;
            float left = SpaceSharing.UpToRoom(missing, affected, static t => t.LimitIsOpen || float.IsInfinity(t.Limit) ? float.PositiveInfinity : 0f);
            if (left > 0f) SpaceSharing.Evenly(left, affected);
            Plan();
        }
        foreach (var track in tracks.List)
        {
            track.LimitIsOpen = staysOpen && track.IsTouched && float.IsInfinity(track.Limit);
            if (track.IsTouched) track.Limit = LimitSoFar(track) + track.Planned;
            (track.Planned, track.IsTouched) = (0f, false);
        }
    }

    private static float LimitSoFar(GridTrack track) => float.IsInfinity(track.Limit) ? track.Size : track.Limit;

    /// <summary>Fills affected and preferred for one item; false when no track takes part.</summary>
    private bool Collect(GridSpan span, bool flexible, Func<GridTrack, bool> takesPart, Func<GridTrack, bool> isPreferred)
    {
        affected.Clear();
        preferred.Clear();
        for (int i = span.Start; i < span.End; i++)
        {
            var track = tracks.List[i];
            if (!takesPart(track) || (flexible && track.Flex == null)) continue;
            affected.Add(track);
            if (isPreferred(track)) preferred.Add(track);
        }
        return affected.Count > 0;
    }

    /// <summary>Items of a group do not add up: each track grows by the largest share.</summary>
    private void Plan()
    {
        foreach (var track in affected)
        {
            track.Planned = Math.Max(track.Planned, track.Share);
            track.Share = 0f;
        }
    }
}
