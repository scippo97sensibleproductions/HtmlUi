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

    /// <summary>Reads an angle or "to" with a side or corner.</summary>
    public static bool TryLinear(string part, out GradientImage gradient, out bool hasPrelude)
    {
        gradient = new LinearGradient();
        string[] words = part.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        LinearGradient? directed = words switch
        {
            [_] when LengthParser.TryParseAngle(words[0], out float angle) => new() { AngleDeg = angle },
            ["to", "top"] => new() { AngleDeg = 0f },
            ["to", "right"] => new() { AngleDeg = 90f },
            ["to", "bottom"] => new() { AngleDeg = 180f },
            ["to", "left"] => new() { AngleDeg = 270f },
            ["to", "top", "left"] or ["to", "left", "top"] => new() { Corner = GradientCorner.TopLeft },
            ["to", "top", "right"] or ["to", "right", "top"] => new() { Corner = GradientCorner.TopRight },
            ["to", "bottom", "right"] or ["to", "right", "bottom"] => new() { Corner = GradientCorner.BottomRight },
            ["to", "bottom", "left"] or ["to", "left", "bottom"] => new() { Corner = GradientCorner.BottomLeft },
            _ => null,
        };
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
            string token = tokens[i].ToLowerInvariant();
            if (token == "at")
            {
                if (!PositionParser.TryParse(tokens[(i + 1)..], context, out Length x, out Length y)) return false;
                gradient = new RadialGradient { Circle = isCircle, CenterX = x, CenterY = y };
                return true;
            }
            if (token is not ("circle" or "ellipse" or "farthest-corner")) return false;
            if (token != "farthest-corner") isCircle = token == "circle";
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
        hasPrelude = tokens.Length > 0 && tokens[0].ToLowerInvariant() is "from" or "at";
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
