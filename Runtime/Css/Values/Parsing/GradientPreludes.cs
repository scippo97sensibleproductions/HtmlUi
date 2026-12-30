#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>
/// Reads what may stand before the colour stops, such as an angle, for each kind of gradient. Every method returns false
/// for invalid text, and hasPrelude is false when the part is already the first colour stop.
/// </summary>
internal static class GradientPreludes
{
    /// <summary>Reports whether the part begins with a colour stop rather than a prelude keyword.</summary>
    public static bool StartsWithColor(string part, in ValueContext context)
    {
        string[] tokens = TopLevelSplit.Tokens(part);
        return tokens.Length > 0 && ColorParser.TryParse(tokens[0], context, out _);
    }

    /// <summary>Matches "to" plus a side or corner, in any case; an angle alone also directs.</summary>
    private static LinearGradient? Directed(string[] words)
    {
        if (words.Length == 1 && LengthParser.TryParseAngle(words[0], out float angle)) return new() { AngleDeg = angle };
        if (words.Length < 2 || !words[0].Equals("to", StringComparison.OrdinalIgnoreCase)) return null;
        bool side(string word, string expected) => word.Equals(expected, StringComparison.OrdinalIgnoreCase);
        if (words.Length == 2)
        {
            if (side(words[1], "top")) return new() { AngleDeg = 0f };
            if (side(words[1], "right")) return new() { AngleDeg = 90f };
            if (side(words[1], "bottom")) return new() { AngleDeg = 180f };
            if (side(words[1], "left")) return new() { AngleDeg = 270f };
            return null;
        }
        if (words.Length == 3)
        {
            if ((side(words[1], "top") && side(words[2], "left")) || (side(words[1], "left") && side(words[2], "top"))) return new() { Corner = GradientCorner.TopLeft };
            if ((side(words[1], "top") && side(words[2], "right")) || (side(words[1], "right") && side(words[2], "top"))) return new() { Corner = GradientCorner.TopRight };
            if ((side(words[1], "bottom") && side(words[2], "right")) || (side(words[1], "right") && side(words[2], "bottom"))) return new() { Corner = GradientCorner.BottomRight };
            if ((side(words[1], "bottom") && side(words[2], "left")) || (side(words[1], "left") && side(words[2], "bottom"))) return new() { Corner = GradientCorner.BottomLeft };
        }
        return null;
    }

    /// <summary>Reads an angle or "to" with a side or corner.</summary>
    public static bool TryLinear(string part, out GradientImage gradient, out bool hasPrelude)
    {
        gradient = new LinearGradient();
        string[] words = part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        LinearGradient? directed = Directed(words);
        if (directed != null) gradient = directed;
        hasPrelude = directed != null;
        return true;
    }

    /// <summary>Reads the shape and the centre.</summary>
    public static bool TryRadial(string part, in ValueContext context, out GradientImage gradient, out bool hasPrelude)
    {
        gradient = new RadialGradient();
        hasPrelude = !StartsWithColor(part, context);
        if (!hasPrelude) return true;
        string[] tokens = TopLevelSplit.Tokens(part);
        bool isCircle = false;
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (token.Equals("at", StringComparison.OrdinalIgnoreCase))
            {
                if (!PositionParser.TryParse(tokens[(i + 1)..], context, out Length x, out Length y)) return false;
                gradient = new RadialGradient { Circle = isCircle, CenterX = x, CenterY = y };
                return true;
            }
            if (!token.Equals("circle", StringComparison.OrdinalIgnoreCase) && !token.Equals("ellipse", StringComparison.OrdinalIgnoreCase) && !token.Equals("farthest-corner", StringComparison.OrdinalIgnoreCase)) return false;
            if (!token.Equals("farthest-corner", StringComparison.OrdinalIgnoreCase)) isCircle = token.Equals("circle", StringComparison.OrdinalIgnoreCase);
        }
        gradient = new RadialGradient { Circle = isCircle };
        return tokens.Length > 0;
    }

    /// <summary>Reads the start angle and the centre.</summary>
    public static bool TryConic(string part, in ValueContext context, out GradientImage gradient, out bool hasPrelude)
    {
        var conic = new ConicGradient();
        gradient = conic;
        string[] tokens = TopLevelSplit.Tokens(part);
        hasPrelude = tokens.Length > 0 && (tokens[0].Equals("from", StringComparison.OrdinalIgnoreCase) || tokens[0].Equals("at", StringComparison.OrdinalIgnoreCase));
        if (!hasPrelude) return tokens.Length > 0;
        int i = 0;
        if (tokens[0].Equals("from", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Length < 2 || !LengthParser.TryParseAngle(tokens[1], out float angle)) return false;
            gradient = conic = conic with { AngleDeg = angle };
            i = 2;
        }
        if (i == tokens.Length) return true;
        if (!tokens[i].Equals("at", StringComparison.OrdinalIgnoreCase)) return false;
        if (!PositionParser.TryParse(tokens[(i + 1)..], context, out Length x, out Length y)) return false;
        gradient = conic with { CenterX = x, CenterY = y };
        return true;
    }
}
