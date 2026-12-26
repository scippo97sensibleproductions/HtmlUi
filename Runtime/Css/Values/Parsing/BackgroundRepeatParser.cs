#nullable enable
namespace HtmlUi.Css;

/// <summary>Parses background repeat keywords once for both the longhand and the shorthand.</summary>
internal static class BackgroundRepeatParser
{
    /// <summary>Reports whether a lower-cased token is a repeat keyword.</summary>
    public static bool IsKeyword(string lower) => lower is "repeat" or "no-repeat" or "repeat-x" or "repeat-y" or "space" or "round";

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
        string first = tokens[index].ToLowerInvariant();
        if (first is "space" or "round") return false;
        if (first is "repeat-x" or "repeat-y")
        {
            if (index + 1 < tokens.Length && IsKeyword(tokens[index + 1].ToLowerInvariant())) return false;
            x = first == "repeat-x" ? BackgroundRepeat.Repeat : BackgroundRepeat.NoRepeat;
            y = first == "repeat-x" ? BackgroundRepeat.NoRepeat : BackgroundRepeat.Repeat;
            return true;
        }
        if (!TrySingle(tokens[index], out BackgroundRepeat fx)) return false;
        x = fx;
        y = fx;
        if (index + 1 < tokens.Length)
        {
            string second = tokens[index + 1].ToLowerInvariant();
            if (second is "repeat" or "no-repeat")
            {
                index++;
                y = second == "repeat" ? BackgroundRepeat.Repeat : BackgroundRepeat.NoRepeat;
                return true;
            }
            if (second is "repeat-x" or "repeat-y" or "space" or "round") return false;
        }
        return true;
    }

    private static bool TryParseOne(string token, out (BackgroundRepeat X, BackgroundRepeat Y) repeat)
    {
        repeat = (BackgroundRepeat.Repeat, BackgroundRepeat.Repeat);
        string lower = token.ToLowerInvariant();
        if (lower == "repeat-x") { repeat = (BackgroundRepeat.Repeat, BackgroundRepeat.NoRepeat); return true; }
        if (lower == "repeat-y") { repeat = (BackgroundRepeat.NoRepeat, BackgroundRepeat.Repeat); return true; }
        if (!TrySingle(token, out BackgroundRepeat value)) return false;
        repeat = (value, value);
        return true;
    }

    /// <summary>One axis value: <c>repeat</c> or <c>no-repeat</c> (the repeat-x/y forms are handled one level up).</summary>
    private static bool TrySingle(string token, out BackgroundRepeat repeat)
    {
        repeat = BackgroundRepeat.Repeat;
        string lower = token.ToLowerInvariant();
        if (lower == "repeat") return true;
        if (lower == "no-repeat") { repeat = BackgroundRepeat.NoRepeat; return true; }
        return false;
    }
}
