#nullable enable
using System;
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Smooth changes to properties, written as lists that repeat cyclically until the properties run out.</summary>
internal static class TransitionProperties
{
    private static readonly ListComparer<string> PropertiesComparer = new((a, b) => a == b);
    private static readonly ListComparer<float> FloatsComparer = new((a, b) => a == b);
    private static readonly ListComparer<Easing> EasingsComparer = new(static (a, b) => a == b);

    private static readonly LonghandHandler Property = new Longhand<ImmutableArray<string>>("transition-property",
        s => s.TransitionLists.Properties, SetProperties, ParseTransitionProperties)
    {
        Initial = "all", Affects = DirtyFlags.Paint, Syntax = "none | all | <custom-ident>#",
        Description = "Which properties change smoothly instead of at once.", Example = "transition-property: opacity",
        Comparer = PropertiesComparer,
    };

    private static readonly LonghandHandler Duration = new Longhand<ImmutableArray<float>>("transition-duration",
        s => s.TransitionLists.Durations, SetDurations, ParseDurations)
    {
        Initial = "0s", Affects = DirtyFlags.Paint, Syntax = "<time>#",
        Description = "How long each smooth change takes.", Example = "transition-duration: 0.3s",
        Comparer = FloatsComparer,
    };

    private static readonly LonghandHandler Delay = new Longhand<ImmutableArray<float>>("transition-delay",
        s => s.TransitionLists.Delays, SetDelays, ParseDelays)
    {
        Initial = "0s", Affects = DirtyFlags.Paint, Syntax = "<time>#",
        Description = "How long to wait before each smooth change starts; a negative value starts partway through.", Example = "transition-delay: -0.1s",
        Comparer = FloatsComparer,
    };

    private static readonly LonghandHandler TimingFunction = new Longhand<ImmutableArray<Easing>>("transition-timing-function",
        s => s.TransitionLists.Easings, SetEasings, ParseEasings)
    {
        Initial = "ease", Affects = DirtyFlags.Paint, Syntax = "<easing-function>#",
        Description = "The pace of each smooth change from start to finish.", Example = "transition-timing-function: linear",
        Comparer = EasingsComparer,
    };

    /// <summary>All transition longhands plus the <c>transition</c> shorthand.</summary>
    public static PropertyHandler[] All { get; } =
    [
        Property, Duration, Delay, TimingFunction,
        new CustomShorthand("transition", ApplyShorthand, Property, Duration, Delay, TimingFunction)
        {
            Syntax = "<single-transition>#",
            Description = "Property, duration, pace and delay of one or more smooth changes in one.", Example = "transition: opacity 0.3s ease 0.1s",
        },
    ];

    /// <summary>Replaces the Properties list, leaving the other transition lists intact.</summary>
    private static void SetProperties(ComputedStyle style, ImmutableArray<string> properties)
        => style.TransitionLists = style.TransitionLists with { Properties = properties };

    /// <summary>Replaces the Durations list.</summary>
    private static void SetDurations(ComputedStyle style, ImmutableArray<float> durations)
        => style.TransitionLists = style.TransitionLists with { Durations = durations };

    /// <summary>Replaces the Delays list.</summary>
    private static void SetDelays(ComputedStyle style, ImmutableArray<float> delays)
        => style.TransitionLists = style.TransitionLists with { Delays = delays };

    /// <summary>Replaces the Easings list.</summary>
    private static void SetEasings(ComputedStyle style, ImmutableArray<Easing> easings)
        => style.TransitionLists = style.TransitionLists with { Easings = easings };

    /// <summary>The <c>transition</c> shorthand: <c>none</c> resets, otherwise the full grammar decides.</summary>
    private static bool ApplyShorthand(ComputedStyle target, string value, in ValueContext context)
    {
        if (Parse.IsKeyword(value, "none"))
        {
            target.TransitionLists = new TransitionLists { Properties = ["none"] };
            return true;
        }
        if (!AnimationParser.TryParseTransitions(value, out ImmutableArray<TransitionSpec> specs)) return false;
        target.TransitionLists = TransitionLists.FromSpecs(specs);
        return true;
    }

    /// <summary>Comma list of transitioned property names.</summary>
    private static bool ParseTransitionProperties(string text, in ValueContext context, out ImmutableArray<string> properties)
        => CommaList.TryParse(text, ParseTransitionProperty, out properties);

    /// <summary>One name: <c>all</c>, <c>none</c>, or an identifier (stored lower-cased).</summary>
    private static bool ParseTransitionProperty(string part, out string property)
    {
        property = string.Empty;
        string t = part.Trim();
        if (t.Length == 0) return false;
        if (t.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            property = "all";
            return true;
        }
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            property = "none";
            return true;
        }
        if (!AnimationSpecParser.IsIdentifierLike(t)) return false;
        property = t.ToLowerInvariant();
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

    /// <summary>One time; negative starts partway through.</summary>
    private static bool ParseDelay(string part, out float seconds)
        => LengthParser.TryParseTime(part, out seconds);

    /// <summary>Comma list of timing functions.</summary>
    private static bool ParseEasings(string text, in ValueContext context, out ImmutableArray<Easing> easings)
        => CommaList.TryParse(text, EasingParser.TryParse, out easings);
}
