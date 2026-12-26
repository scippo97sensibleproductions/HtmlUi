#nullable enable
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>The animation-* lists as written; the names decide how many animations there are, shorter lists repeat.</summary>
internal sealed record AnimationLists
{
    /// <summary>Initial values: a single unnamed animation (plays nothing).</summary>
    public static AnimationLists Initial { get; } = new();

    /// <summary>Keyframe names; decides how many animations exist. <c>none</c> entries are skipped.</summary>
    public ImmutableArray<string> Names { get; init; } = ["none"];

    /// <summary>Per-animation durations in seconds, repeated cyclically.</summary>
    public ImmutableArray<float> Durations { get; init; } = [0f];

    /// <summary>Per-animation delays in seconds, repeated cyclically.</summary>
    public ImmutableArray<float> Delays { get; init; } = [0f];

    /// <summary>Per-animation timing functions, repeated cyclically.</summary>
    public ImmutableArray<Easing> Easings { get; init; } = [Easing.Ease];

    /// <summary>Per-animation iteration counts, repeated cyclically.</summary>
    public ImmutableArray<float> Iterations { get; init; } = [1f];

    /// <summary>Per-animation (alternate, reverse) directions, repeated cyclically.</summary>
    public ImmutableArray<(bool Alternate, bool Reverse)> Directions { get; init; } = [(false, false)];

    /// <summary>Per-animation (forwards, backwards) fill modes, repeated cyclically.</summary>
    public ImmutableArray<(bool Forwards, bool Backwards)> FillModes { get; init; } = [(false, false)];

    /// <summary>Per-animation paused flags, repeated cyclically.</summary>
    public ImmutableArray<bool> Paused { get; init; } = [false];

    /// <summary>Builds the running animations from the lists; other lists repeat cyclically and "none" names are left out.</summary>
    public ImmutableArray<AnimationSpec> ToSpecs()
    {
        List<AnimationSpec> specs = [];
        for (int i = 0; i < Names.Length; i++)
        {
            if (Names[i] == "none") continue;
            specs.Add(new AnimationSpec
            {
                Name = Names[i],
                Duration = Durations[i % Durations.Length],
                Delay = Delays[i % Delays.Length],
                Easing = Easings[i % Easings.Length],
                Iterations = Iterations[i % Iterations.Length],
                Alternate = Directions[i % Directions.Length].Alternate,
                Reverse = Directions[i % Directions.Length].Reverse,
                FillForwards = FillModes[i % FillModes.Length].Forwards,
                FillBackwards = FillModes[i % FillModes.Length].Backwards,
                Paused = Paused[i % Paused.Length],
            });
        }
        return [.. specs];
    }

    /// <summary>Builds the lists from running animations so a shorthand and its longhands agree.</summary>
    public static AnimationLists FromSpecs(ImmutableArray<AnimationSpec> specs)
    {
        if (specs.Length == 0) return Initial;
        return new AnimationLists
        {
            Names = [.. specs.Select(static s => s.Name)],
            Durations = [.. specs.Select(static s => s.Duration)],
            Delays = [.. specs.Select(static s => s.Delay)],
            Easings = [.. specs.Select(static s => s.Easing)],
            Iterations = [.. specs.Select(static s => s.Iterations)],
            Directions = [.. specs.Select(static s => (s.Alternate, s.Reverse))],
            FillModes = [.. specs.Select(static s => (s.FillForwards, s.FillBackwards))],
            Paused = [.. specs.Select(static s => s.Paused)],
        };
    }
}
