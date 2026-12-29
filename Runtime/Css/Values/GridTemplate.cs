#nullable enable
using System;
using System.Collections.Immutable;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>
/// The value of grid-template-columns or grid-template-rows. A repeat() with a number is written out in Leading.
/// Repeated holds the tracks of auto-fill or auto-fit, which layout repeats, and Trailing the ones after them.
/// </summary>
public sealed record GridTemplate(
    ImmutableArray<GridTrackSize> Leading, GridRepeat Repeat, ImmutableArray<GridTrackSize> Repeated, ImmutableArray<GridTrackSize> Trailing)
{
    /// <summary>No written tracks.</summary>
    public static GridTemplate None { get; } = new([], GridRepeat.None, [], []);

    /// <summary>Compares the tracks, because two arrays with the same content count as different otherwise.</summary>
    public bool Equals(GridTemplate? other)
        => other != null && Repeat == other.Repeat && Leading.SequenceEqual(other.Leading)
            && Repeated.SequenceEqual(other.Repeated) && Trailing.SequenceEqual(other.Trailing);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Repeat);
        foreach (var track in Leading) hash.Add(track);
        foreach (var track in Repeated) hash.Add(track);
        foreach (var track in Trailing) hash.Add(track);
        return hash.ToHashCode();
    }
}
