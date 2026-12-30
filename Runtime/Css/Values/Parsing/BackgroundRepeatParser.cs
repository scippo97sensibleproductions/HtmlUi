#nullable enable
namespace HtmlUi.Css;

/// <summary>Parses background repeat keywords once for both the longhand and the shorthand.</summary>
internal static class BackgroundRepeatParser
{
    /// <summary>Reports whether a token is a repeat keyword, in any case.</summary>
    public static bool IsKeyword(string token) =>
        "repeat".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "no-repeat".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "repeat-x".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "repeat-y".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "space".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "round".Equals(token, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>Parses a repeat part (one or two keywords, or repeat-x/y).</summary>
    public static bool TryParse(string text, out (BackgroundRepeat X, BackgroundRepeat Y) repeat)
    {
        repeat = default;
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length == 1) return TryParseOne(tokens[0], out repeat);
        if (tokens.Length == 2)
        {
            if (!TrySingle(tokens[0], out BackgroundRepeat x)) return false;
            if (!TrySingle(tokens[1], out BackgroundRepeat y)) return false;
            repeat = (x, y);
            return true;
        }
        return false;
    }

    /// <summary>Parses the repeat group at the cursor in the shorthand, advancing past a second keyword.</summary>
    public static bool TryParseGroup(string[] tokens, ref int index, out BackgroundRepeat x, out BackgroundRepeat y)
    {
        x = BackgroundRepeat.Repeat;
        y = BackgroundRepeat.Repeat;
        string first = tokens[index];
        if (first.Equals("space", System.StringComparison.OrdinalIgnoreCase) || first.Equals("round", System.StringComparison.OrdinalIgnoreCase)) return false;
        if (first.Equals("repeat-x", System.StringComparison.OrdinalIgnoreCase) || first.Equals("repeat-y", System.StringComparison.OrdinalIgnoreCase))
        {
            if (index + 1 < tokens.Length && IsKeyword(tokens[index + 1])) return false;
            x = first.Equals("repeat-x", System.StringComparison.OrdinalIgnoreCase) ? BackgroundRepeat.Repeat : BackgroundRepeat.NoRepeat;
            y = first.Equals("repeat-x", System.StringComparison.OrdinalIgnoreCase) ? BackgroundRepeat.NoRepeat : BackgroundRepeat.Repeat;
            return true;
        }
        if (!TrySingle(tokens[index], out BackgroundRepeat fx)) return false;
        x = fx;
        y = fx;
        if (index + 1 < tokens.Length)
        {
            string second = tokens[index + 1];
            if (second.Equals("repeat", System.StringComparison.OrdinalIgnoreCase) || second.Equals("no-repeat", System.StringComparison.OrdinalIgnoreCase))
            {
                index++;
                y = second.Equals("repeat", System.StringComparison.OrdinalIgnoreCase) ? BackgroundRepeat.Repeat : BackgroundRepeat.NoRepeat;
                return true;
            }
            if (second.Equals("repeat-x", System.StringComparison.OrdinalIgnoreCase) || second.Equals("repeat-y", System.StringComparison.OrdinalIgnoreCase)
                || second.Equals("space", System.StringComparison.OrdinalIgnoreCase) || second.Equals("round", System.StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    private static bool TryParseOne(string token, out (BackgroundRepeat X, BackgroundRepeat Y) repeat)
    {
        repeat = (BackgroundRepeat.Repeat, BackgroundRepeat.Repeat);
        if (token.Equals("repeat-x", System.StringComparison.OrdinalIgnoreCase)) { repeat = (BackgroundRepeat.Repeat, BackgroundRepeat.NoRepeat); return true; }
        if (token.Equals("repeat-y", System.StringComparison.OrdinalIgnoreCase)) { repeat = (BackgroundRepeat.NoRepeat, BackgroundRepeat.Repeat); return true; }
        if (!TrySingle(token, out BackgroundRepeat value)) return false;
        repeat = (value, value);
        return true;
    }

    /// <summary>One axis value: <c>repeat</c> or <c>no-repeat</c> (the repeat-x/y forms are handled one level up).</summary>
    private static bool TrySingle(string token, out BackgroundRepeat repeat)
    {
        repeat = BackgroundRepeat.Repeat;
        if (token.Equals("repeat", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (token.Equals("no-repeat", System.StringComparison.OrdinalIgnoreCase)) { repeat = BackgroundRepeat.NoRepeat; return true; }
        return false;
    }
}
