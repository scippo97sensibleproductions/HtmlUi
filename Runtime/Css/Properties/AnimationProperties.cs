#nullable enable
using System;
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Keyframe animations, written as lists that repeat cyclically until the names run out.</summary>
internal static class AnimationProperties
{
    private static readonly Keywords<(bool Alternate, bool Reverse)> Directions = new(
        ("normal", (false, false)), ("reverse", (false, true)),
        ("alternate", (true, false)), ("alternate-reverse", (true, true)));

    private static readonly Keywords<(bool Forwards, bool Backwards)> FillModes = new(
        ("none", (false, false)), ("forwards", (true, false)),
        ("backwards", (false, true)), ("both", (true, true)));

    private static readonly Keywords<bool> PlayStates = new(
        ("running", false), ("paused", true));

    private static readonly ListComparer<string> NamesComparer = new((a, b) => a == b);
    private static readonly ListComparer<float> FloatsComparer = new((a, b) => a == b);
    private static readonly ListComparer<Easing> EasingsComparer = new(static (a, b) => a == b);
    private static readonly ListComparer<(bool Alternate, bool Reverse)> DirectionsComparer = new((a, b) => a == b);
    private static readonly ListComparer<(bool Forwards, bool Backwards)> FillModesComparer = new((a, b) => a == b);
    private static readonly ListComparer<bool> PlayStatesComparer = new((a, b) => a == b);

    private static readonly LonghandHandler Name = new Longhand<ImmutableArray<string>>("animation-name",
        s => s.AnimationLists.Names, SetNames, ParseAnimationNames)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <custom-ident> | <string>#",
        Description = "The keyframes to play; none plays nothing.", Example = "animation-name: spin",
        Comparer = NamesComparer,
    };

    private static readonly LonghandHandler Duration = new Longhand<ImmutableArray<float>>("animation-duration",
        s => s.AnimationLists.Durations, SetDurations, ParseDurations)
    {
        Initial = "0s", Affects = DirtyFlags.Paint, Syntax = "<time>#",
        Description = "How long one run of each animation takes.", Example = "animation-duration: 2s",
        Comparer = FloatsComparer,
    };

    private static readonly LonghandHandler Delay = new Longhand<ImmutableArray<float>>("animation-delay",
        s => s.AnimationLists.Delays, SetDelays, ParseDelays)
    {
        Initial = "0s", Affects = DirtyFlags.Paint, Syntax = "<time>#",
        Description = "How long to wait before the animation starts; a negative value starts partway through.", Example = "animation-delay: -0.5s",
        Comparer = FloatsComparer,
    };

    private static readonly LonghandHandler TimingFunction = new Longhand<ImmutableArray<Easing>>("animation-timing-function",
        s => s.AnimationLists.Easings, SetEasings, ParseEasings)
    {
        Initial = "ease", Affects = DirtyFlags.Paint, Syntax = "<easing-function>#",
        Description = "The pace of each animation from start to finish.", Example = "animation-timing-function: ease-in-out",
        Comparer = EasingsComparer,
    };

    private static readonly LonghandHandler IterationCount = new Longhand<ImmutableArray<float>>("animation-iteration-count",
        s => s.AnimationLists.Iterations, SetIterations, ParseIterationCounts)
    {
        Initial = "1", Affects = DirtyFlags.Paint, Syntax = "[<number> | infinite]#",
        Description = "How often each animation repeats; infinite never stops.", Example = "animation-iteration-count: infinite",
        Comparer = FloatsComparer,
    };

    private static readonly LonghandHandler Direction = new Longhand<ImmutableArray<(bool Alternate, bool Reverse)>>("animation-direction",
        s => s.AnimationLists.Directions, SetDirections, ParseDirections)
    {
        Initial = "normal", Affects = DirtyFlags.Paint, Syntax = Directions.Syntax + "#",
        Description = "Whether each run plays forwards, backwards, or alternating between the two.", Example = "animation-direction: alternate",
        Comparer = DirectionsComparer,
    };

    private static readonly LonghandHandler FillMode = new Longhand<ImmutableArray<(bool Forwards, bool Backwards)>>("animation-fill-mode",
        s => s.AnimationLists.FillModes, SetFillModes, ParseFillModes)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = FillModes.Syntax + "#",
        Description = "Whether the first or last keyframe shows while the animation is waiting or finished.", Example = "animation-fill-mode: both",
        Comparer = FillModesComparer,
    };

    private static readonly LonghandHandler PlayState = new Longhand<ImmutableArray<bool>>("animation-play-state",
        s => s.AnimationLists.Paused, SetPaused, ParsePlayStates)
    {
        Initial = "running", Affects = DirtyFlags.Paint, Syntax = PlayStates.Syntax + "#",
        Description = "Whether each animation advances or holds its place.", Example = "animation-play-state: paused",
        Comparer = PlayStatesComparer,
    };

    /// <summary>All animation longhands, the <c>animation</c> shorthand, and the transition properties.</summary>
    public static PropertyHandler[] All { get; } =
    [
        Name, Duration, Delay, TimingFunction, IterationCount, Direction, FillMode, PlayState,
        new CustomShorthand("animation", ApplyShorthand, Name, Duration, Delay, TimingFunction, IterationCount, Direction, FillMode, PlayState)
        {
            Syntax = "<single-animation>#",
            Description = "Name, times, pace, repeats and direction of one or more animations in one.", Example = "animation: spin 2s ease-in-out 0.5s infinite alternate",
        },
        .. TransitionProperties.All,
    ];

    /// <summary>Replaces the Names list, leaving the other animation lists intact.</summary>
    private static void SetNames(ComputedStyle style, ImmutableArray<string> names)
        => style.AnimationLists = style.AnimationLists with { Names = names };

    /// <summary>Replaces the Durations list.</summary>
    private static void SetDurations(ComputedStyle style, ImmutableArray<float> durations)
        => style.AnimationLists = style.AnimationLists with { Durations = durations };

    /// <summary>Replaces the Delays list.</summary>
    private static void SetDelays(ComputedStyle style, ImmutableArray<float> delays)
        => style.AnimationLists = style.AnimationLists with { Delays = delays };

    /// <summary>Replaces the Easings list.</summary>
    private static void SetEasings(ComputedStyle style, ImmutableArray<Easing> easings)
        => style.AnimationLists = style.AnimationLists with { Easings = easings };

    /// <summary>Replaces the Iterations list.</summary>
    private static void SetIterations(ComputedStyle style, ImmutableArray<float> iterations)
        => style.AnimationLists = style.AnimationLists with { Iterations = iterations };

    private static void SetDirections(ComputedStyle style, ImmutableArray<(bool Alternate, bool Reverse)> directions)
        => style.AnimationLists = style.AnimationLists with { Directions = directions };

    private static void SetFillModes(ComputedStyle style, ImmutableArray<(bool Forwards, bool Backwards)> fills)
        => style.AnimationLists = style.AnimationLists with { FillModes = fills };

    /// <summary>Replaces the Paused list.</summary>
    private static void SetPaused(ComputedStyle style, ImmutableArray<bool> paused)
        => style.AnimationLists = style.AnimationLists with { Paused = paused };

    /// <summary>The <c>animation</c> shorthand: <c>none</c> resets, otherwise the full grammar decides.</summary>
    private static bool ApplyShorthand(ComputedStyle target, string value, in ValueContext context)
    {
        if (Parse.IsKeyword(value, "none"))
        {
            target.AnimationLists = AnimationLists.Initial;
            return true;
        }
        if (!AnimationParser.TryParseAnimations(value, out ImmutableArray<AnimationSpec> specs)) return false;
        target.AnimationLists = AnimationLists.FromSpecs(specs);
        return true;
    }

    /// <summary>Comma list of keyframes names.</summary>
    private static bool ParseAnimationNames(string text, in ValueContext context, out ImmutableArray<string> names)
    {
        return CommaList.TryParse(text, ParseAnimationName, out names);
    }

    /// <summary>One name: quoted verbatim, <c>none</c>, or an identifier-like token.</summary>
    private static bool ParseAnimationName(string part, out string name)
    {
        name = string.Empty;
        string t = part.Trim();
        if (t.Length == 0) return false;
        if (ValueTokenizer.TryUnquote(t, out string unquoted))
        {
            name = unquoted;
            return name.Length > 0;
        }
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            name = "none";
            return true;
        }
        if (!AnimationSpecParser.IsIdentifierLike(t)) return false;
        name = t;
        return true;
    }

    /// <summary>Comma list of durations.</summary>
    private static bool ParseDurations(string text, in ValueContext context, out ImmutableArray<float> durations)
        => CommaList.TryParse(text, ParseDuration, out durations);

    /// <summary>One non-negative time.</summary>
    private static bool ParseDuration(string part, out float seconds)
        => LengthParser.TryParseTime(part, out seconds) && seconds >= 0f;

    /// <summary>Comma list of delays.</summary>
    private static bool ParseDelays(string text, in ValueContext context, out ImmutableArray<float> delays)
        => CommaList.TryParse(text, ParseDelay, out delays);

    /// <summary>One time; negative starts partway through, as CSS allows.</summary>
    private static bool ParseDelay(string part, out float seconds)
        => LengthParser.TryParseTime(part, out seconds);

    /// <summary>Comma list of timing functions.</summary>
    private static bool ParseEasings(string text, in ValueContext context, out ImmutableArray<Easing> easings)
        => CommaList.TryParse(text, EasingParser.TryParse, out easings);

    /// <summary>Comma list of iteration counts.</summary>
    private static bool ParseIterationCounts(string text, in ValueContext context, out ImmutableArray<float> counts)
        => CommaList.TryParse(text, ParseIterationCount, out counts);

    /// <summary>One count: <c>infinite</c> or a non-negative number.</summary>
    private static bool ParseIterationCount(string part, out float count)
    {
        if (part.Trim().Equals("infinite", StringComparison.OrdinalIgnoreCase))
        {
            count = float.PositiveInfinity;
            return true;
        }
        return LengthParser.TryParseNumber(part, out count) && count >= 0f;
    }

    private static bool ParseDirections(string text, in ValueContext context, out ImmutableArray<(bool Alternate, bool Reverse)> directions)
    {
        var keywords = Directions;
        return CommaList.TryParse(text, (string p, out (bool Alternate, bool Reverse) item) =>
        {
            ValueContext ignored = default;
            return keywords.TryParse(p, ignored, out item);
        }, out directions);
    }

    private static bool ParseFillModes(string text, in ValueContext context, out ImmutableArray<(bool Forwards, bool Backwards)> fills)
    {
        var keywords = FillModes;
        return CommaList.TryParse(text, (string p, out (bool Forwards, bool Backwards) item) =>
        {
            ValueContext ignored = default;
            return keywords.TryParse(p, ignored, out item);
        }, out fills);
    }

    /// <summary>Comma list of play states (running/paused).</summary>
    private static bool ParsePlayStates(string text, in ValueContext context, out ImmutableArray<bool> states)
    {
        var keywords = PlayStates;
        return CommaList.TryParse(text, (string p, out bool item) =>
        {
            ValueContext ignored = default;
            return keywords.TryParse(p, ignored, out item);
        }, out states);
    }
}
