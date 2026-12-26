#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Parses gradient colour stops, expanding a double position into two stops.</summary>
internal static class GradientStopParser
{
    /// <summary>Parses one comma part into one or two stops.</summary>
    public static bool TryParse(string part, in ValueContext context, bool isConic, List<GradientStop> stops)
    {
        string[] tokens = TopLevelSplit.Tokens(part);
        if (tokens.Length == 0) return false;
        if (!ColorParser.TryParse(tokens[0], context, out Color4 color)) return false;
        if (tokens.Length == 1)
        {
            stops.Add(new GradientStop(color, null));
            return true;
        }
        if (tokens.Length == 2)
        {
            if (!TryPosition(tokens[1], context, isConic, out Length position)) return false;
            stops.Add(new GradientStop(color, position));
            return true;
        }
        if (tokens.Length == 3)
        {
            if (!TryPosition(tokens[1], context, isConic, out Length first)) return false;
            if (!TryPosition(tokens[2], context, isConic, out Length second)) return false;
            stops.Add(new GradientStop(color, first));
            stops.Add(new GradientStop(color, second));
            return true;
        }
        return false;
    }

    /// <summary>One stop position: a length/percent, or for conic gradients an angle folded to a percent of a turn.</summary>
    private static bool TryPosition(string token, in ValueContext context, bool isConic, out Length position)
    {
        position = Length.Zero;
        if (isConic)
        {
            string t = token.Trim();
            if (t.EndsWith("%", StringComparison.Ordinal))
            {
                if (!ValueTokenizer.TryParseWholeNumber(t.AsSpan(0, t.Length - 1).ToString(), out float percent)) return false;
                position = Length.FromPercent(percent);
                return true;
            }
            if (!LengthParser.TryParseAngle(t, out float degrees)) return false;
            position = Length.FromPercent(degrees / 360f * 100f);
            return true;
        }
        return LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out position) && position.Kind == LengthKind.Value;
    }
}
