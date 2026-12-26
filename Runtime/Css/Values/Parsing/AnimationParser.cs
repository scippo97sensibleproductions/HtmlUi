#nullable enable
using System;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses animation and transition comma lists where time positions are positional.</summary>
internal static class AnimationParser
{
    /// <summary>Parses a comma list of animation shorthands.</summary>
    public static bool TryParseAnimations(string text, out ImmutableArray<AnimationSpec> animations)
    {
        animations = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (text.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        return CommaList.TryParse(text, AnimationSpecParser.TryParse, out animations);
    }

    /// <summary>Parses a comma list of transition shorthands.</summary>
    public static bool TryParseTransitions(string text, out ImmutableArray<TransitionSpec> transitions)
    {
        transitions = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (text.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        return CommaList.TryParse(text, TransitionSpecParser.TryParse, out transitions);
    }
}
