#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Shares space among tracks by adding to their Share.</summary>
internal static class SpaceSharing
{
    /// <summary>Space below this is rounding noise.</summary>
    internal const float Noise = 0.0001f;

    /// <summary>The same for every track, but no more than each has room for. Returns what nobody took.</summary>
    public static float UpToRoom(float space, List<GridTrack> tracks, Func<GridTrack, float> roomOf)
    {
        var open = new List<GridTrack>(tracks);
        while (space > Noise)
        {
            open.RemoveAll(track => roomOf(track) - track.Share <= Noise);
            if (open.Count == 0) break;
            float step = space / open.Count;
            foreach (var track in open) step = Math.Min(step, roomOf(track) - track.Share);
            foreach (var track in open) track.Share += step;
            space -= step * open.Count;
        }
        return Math.Max(0f, space);
    }

    /// <summary>The same for every track, without a limit.</summary>
    public static void Evenly(float space, List<GridTrack> tracks)
    {
        foreach (var track in tracks) track.Share += space / tracks.Count;
    }

    /// <summary>By the flex factors; tracks that all have the factor 0 share evenly.</summary>
    public static void ByFlex(float space, List<GridTrack> tracks)
    {
        float factors = 0f;
        foreach (var track in tracks) factors += track.Flex ?? 0f;
        if (factors <= 0f) Evenly(space, tracks);
        else foreach (var track in tracks) track.Share += space * (track.Flex ?? 0f) / factors;
    }
}
