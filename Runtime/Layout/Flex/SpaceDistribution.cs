#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>What justify-content and align-content do with free space: room before the first part and extra room between parts.</summary>
internal readonly record struct SpaceDistribution(float Start, float Between)
{
    /// <summary>Overflowing content may be centred or pushed to the end, but never pulled apart.</summary>
    public static SpaceDistribution Of(Align align, float free, int count)
    {
        float spread = Math.Max(0f, free);
        return align switch
        {
            Align.End => new(free, 0f),
            Align.Center => new(free / 2f, 0f),
            Align.SpaceBetween when count > 1 => new(0f, spread / (count - 1)),
            Align.SpaceAround when count > 0 => new(spread / count / 2f, spread / count),
            Align.SpaceEvenly => new(spread / (count + 1), spread / (count + 1)),
            _ => default,
        };
    }
}
