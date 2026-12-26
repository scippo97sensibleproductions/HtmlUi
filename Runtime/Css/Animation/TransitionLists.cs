#nullable enable
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>The transition-* lists as written; the properties decide how many transitions there are, shorter lists repeat.</summary>
internal sealed record TransitionLists
{
    /// <summary>Initial values: <c>all</c> with zero time, which produces no transition.</summary>
    public static TransitionLists Initial { get; } = new();

    /// <summary>Property names (or <c>all</c>); decides how many transitions exist.</summary>
    public ImmutableArray<string> Properties { get; init; } = ["all"];

    /// <summary>Per-transition durations in seconds, repeated cyclically.</summary>
    public ImmutableArray<float> Durations { get; init; } = [0f];

    /// <summary>Per-transition delays in seconds, repeated cyclically.</summary>
    public ImmutableArray<float> Delays { get; init; } = [0f];

    /// <summary>Per-transition timing functions, repeated cyclically.</summary>
    public ImmutableArray<Easing> Easings { get; init; } = [Easing.Ease];

    /// <summary>Builds the transitions that can run; other lists repeat cyclically and "none" or zero-time entries are left out.</summary>
    public ImmutableArray<TransitionSpec> ToSpecs()
    {
        List<TransitionSpec> specs = [];
        for (int i = 0; i < Properties.Length; i++)
        {
            float duration = Durations[i % Durations.Length];
            float delay = Delays[i % Delays.Length];
            if (Properties[i] == "none" || duration + delay <= 0f) continue;
            specs.Add(new TransitionSpec
            {
                Property = Properties[i],
                Duration = duration,
                Delay = delay,
                Easing = Easings[i % Easings.Length],
            });
        }
        return [.. specs];
    }

    /// <summary>Builds the lists from transitions so a shorthand and its longhands agree.</summary>
    public static TransitionLists FromSpecs(ImmutableArray<TransitionSpec> specs)
    {
        if (specs.Length == 0) return new TransitionLists { Properties = ["none"] };
        return new TransitionLists
        {
            Properties = [.. specs.Select(static s => s.Property)],
            Durations = [.. specs.Select(static s => s.Duration)],
            Delays = [.. specs.Select(static s => s.Delay)],
            Easings = [.. specs.Select(static s => s.Easing)],
        };
    }
}
