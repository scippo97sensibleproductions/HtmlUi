#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses one animation shorthand where token order is free but the two times are positional.</summary>
internal static class AnimationSpecParser
{
    /// <summary>Parses one animation shorthand value into an AnimationSpec.</summary>
    public static bool TryParse(string part, out AnimationSpec spec)
    {
        spec = new AnimationSpec
        {
            Name = "none",
            Duration = 0f,
            Delay = 0f,
            Easing = Easing.Ease,
            Iterations = 1f,
        };
        string[] tokens = TopLevelSplit.Tokens(part);
        if (tokens.Length == 0) return false;
        var seen = new SeenFlags();
        foreach (string token in tokens)
        {
            if (!TryConsumeToken(token, ref spec, ref seen)) return false;
        }
        return seen.Name && spec.Duration >= 0f;
    }

    /// <summary>Gives one token to the part of the spec it belongs to; each part may appear only once.</summary>
    private static bool TryConsumeToken(string token, ref AnimationSpec spec, ref SeenFlags seen)
    {
        if (LengthParser.TryParseTime(token, out float seconds)) return seen.TryTime(ref spec, seconds);
        if (token.Equals("infinite", System.StringComparison.OrdinalIgnoreCase)) { if (seen.Iteration) return false; seen.Iteration = true; spec = spec with { Iterations = float.PositiveInfinity }; return true; }
        if (EasingParser.TryParse(token, out Easing? easing)) { if (seen.Easing) return false; seen.Easing = true; spec = spec with { Easing = easing }; return true; }
        if (token.Equals("normal", System.StringComparison.OrdinalIgnoreCase) || token.Equals("reverse", System.StringComparison.OrdinalIgnoreCase) || token.Equals("alternate", System.StringComparison.OrdinalIgnoreCase) || token.Equals("alternate-reverse", System.StringComparison.OrdinalIgnoreCase)) return seen.TryDirection(ref spec, token);
        if (token.Equals("forwards", System.StringComparison.OrdinalIgnoreCase) || token.Equals("backwards", System.StringComparison.OrdinalIgnoreCase) || token.Equals("both", System.StringComparison.OrdinalIgnoreCase)) return seen.TryFill(ref spec, token);
        if (token.Equals("none", System.StringComparison.OrdinalIgnoreCase)) { if (seen.Name) return false; seen.Name = true; spec = spec with { Name = "none" }; return true; }
        if (token.Equals("running", System.StringComparison.OrdinalIgnoreCase) || token.Equals("paused", System.StringComparison.OrdinalIgnoreCase)) { if (seen.Play) return false; seen.Play = true; spec = spec with { Paused = token.Equals("paused", System.StringComparison.OrdinalIgnoreCase) }; return true; }
        if (LengthParser.TryParseNumber(token, out float count)) return seen.TryIterations(ref spec, count);
        if (seen.Name || !IsIdentifierLike(token)) return false;
        seen.Name = true;
        spec = spec with { Name = token };
        return true;
    }

    /// <summary>Comma list of non-negative durations (shared by animation/transition longhands).</summary>
    public static bool ParseDurations(string text, in ValueContext context, out ImmutableArray<float> durations)
        => CommaList.TryParse(text, ParseDuration, out durations);

    /// <summary>One non-negative time.</summary>
    public static bool ParseDuration(string part, out float seconds)
        => LengthParser.TryParseTime(part, out seconds) && seconds >= 0f;

    /// <summary>Comma list of delays (shared).</summary>
    public static bool ParseDelays(string text, in ValueContext context, out ImmutableArray<float> delays)
        => CommaList.TryParse(text, ParseDelay, out delays);

    /// <summary>One time; negative starts partway through, as CSS allows.</summary>
    public static bool ParseDelay(string part, out float seconds)
        => LengthParser.TryParseTime(part, out seconds);

    /// <summary>Comma list of timing functions (shared).</summary>
    public static bool ParseEasings(string text, in ValueContext context, out ImmutableArray<Easing> easings)
        => CommaList.TryParse(text, EasingParser.TryParse, out easings);

    /// <summary>Reports whether a token is a valid custom identifier (keyframe name or property).</summary>
    public static bool IsIdentifierLike(string token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        string t = token.Trim();
        if (t.Length == 0) return false;
        if (!char.IsLetter(t[0]) && t[0] != '_' && t[0] != '-') return false;
        foreach (char c in t)
        {
            if (!ValueTokenizer.IsIdentChar(c)) return false;
        }
        return true;
    }

    /// <summary>Tracks which shorthand parts have been seen so duplicates fail instead of overwriting.</summary>
    private struct SeenFlags
    {
        public bool Name;
        public bool Easing;
        public bool Iteration;
        public bool Play;
        private bool direction;
        private bool fill;
        private int times;

        /// <summary>Assigns the first time to duration and the second to delay.</summary>
        public bool TryTime(ref AnimationSpec spec, float seconds)
        {
            if (times == 0) spec = spec with { Duration = seconds };
            else if (times == 1) spec = spec with { Delay = seconds };
            else return false;
            times++;
            return true;
        }

        /// <summary>Applies the direction keyword in <paramref name="token"/> once.</summary>
        public bool TryDirection(ref AnimationSpec spec, string token)
        {
            if (direction) return false;
            direction = true;
            spec = spec with { Reverse = token.Equals("reverse", System.StringComparison.OrdinalIgnoreCase) || token.Equals("alternate-reverse", System.StringComparison.OrdinalIgnoreCase) };
            spec = spec with { Alternate = token.Equals("alternate", System.StringComparison.OrdinalIgnoreCase) || token.Equals("alternate-reverse", System.StringComparison.OrdinalIgnoreCase) };
            return true;
        }

        /// <summary>Applies the fill-mode keyword in <paramref name="token"/> once.</summary>
        public bool TryFill(ref AnimationSpec spec, string token)
        {
            if (fill) return false;
            fill = true;
            spec = spec with { FillForwards = token.Equals("forwards", System.StringComparison.OrdinalIgnoreCase) || token.Equals("both", System.StringComparison.OrdinalIgnoreCase) };
            spec = spec with { FillBackwards = token.Equals("backwards", System.StringComparison.OrdinalIgnoreCase) || token.Equals("both", System.StringComparison.OrdinalIgnoreCase) };
            return true;
        }

        /// <summary>Applies a numeric iteration count once.</summary>
        public bool TryIterations(ref AnimationSpec spec, float count)
        {
            if (Iteration || count < 0f) return false;
            Iteration = true;
            spec = spec with { Iterations = count };
            return true;
        }
    }
}
