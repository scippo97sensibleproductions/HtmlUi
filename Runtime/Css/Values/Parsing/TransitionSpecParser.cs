#nullable enable
using HtmlUi.Dom;
namespace HtmlUi.Css;

/// <summary>Parses one transition shorthand where token order is free but the two times are positional.</summary>
internal static class TransitionSpecParser
{
    /// <summary>Parses one transition shorthand value into a TransitionSpec.</summary>
    public static bool TryParse(string part, out TransitionSpec spec)
    {
        spec = new TransitionSpec
        {
            Property = "all",
            Duration = 0f,
            Delay = 0f,
            Easing = Easing.Ease,
        };
        string[] tokens = TopLevelSplit.Tokens(part);
        if (tokens.Length == 0) return false;
        int timeCount = 0;
        bool easingSeen = false;
        bool propertySeen = false;
        foreach (string token in tokens)
        {
            if (LengthParser.TryParseTime(token, out float seconds))
            {
                if (timeCount == 0) spec = spec with { Duration = seconds };
                else if (timeCount == 1) spec = spec with { Delay = seconds };
                else return false;
                timeCount++;
                continue;
            }
            if (EasingParser.TryParse(token, out Easing? easing))
            {
                if (easingSeen) return false;
                easingSeen = true;
                spec = spec with { Easing = easing };
                continue;
            }
            if (propertySeen || !AnimationSpecParser.IsIdentifierLike(token)) return false;
            propertySeen = true;
            spec = spec with { Property = HtmlTags.ToLowerAscii(token) };
        }
        return spec.Duration >= 0f;
    }

    // Property names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
}
