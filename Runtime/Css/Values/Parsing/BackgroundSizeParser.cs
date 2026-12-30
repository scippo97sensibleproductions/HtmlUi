#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses background sizes so the longhand and shorthand interpret auto identically.</summary>
internal static class BackgroundSizeParser
{
    /// <summary>Parses a full size part (one or two tokens) for the longhand.</summary>
    public static bool TryParse(string text, in ValueContext context, out (BackgroundSizeMode Mode, Length X, Length Y) size)
    {
        size = default;
        string t = text.Trim();
        if (t.Equals("cover", StringComparison.OrdinalIgnoreCase)) { size = (BackgroundSizeMode.Cover, Length.Auto, Length.Auto); return true; }
        if (t.Equals("contain", StringComparison.OrdinalIgnoreCase)) { size = (BackgroundSizeMode.Contain, Length.Auto, Length.Auto); return true; }
        string[] tokens = TopLevelSplit.Tokens(t);
        if (tokens.Length == 1)
        {
            if (!TryParseAxis(tokens[0], context, out Length x)) return false;
            size = (x.Kind == LengthKind.Auto ? BackgroundSizeMode.Auto : BackgroundSizeMode.Explicit, x, Length.Auto);
            return true;
        }
        if (tokens.Length == 2)
        {
            if (!TryParseAxis(tokens[0], context, out Length x)) return false;
            if (!TryParseAxis(tokens[1], context, out Length y)) return false;
            size = (x.Kind == LengthKind.Auto && y.Kind == LengthKind.Auto ? BackgroundSizeMode.Auto : BackgroundSizeMode.Explicit, x, y);
            return true;
        }
        return false;
    }

    /// <summary>Parses one size token after the shorthand slash; cover and contain stay whole-size modes.</summary>
    public static bool TryParseAxis(string token, in ValueContext context, out Length value)
    {
        value = Length.Auto;
        if (token.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
        return LengthParser.TryParse(token, context, LengthKeywords.Auto, true, out value);
    }

    /// <summary>Parses the one-or-two token size group that follows a shorthand slash.</summary>
    public static bool TryParseGroup(string[] tokens, ref int index, in ValueContext context, ref BackgroundLayer layer)
    {
        if (index + 1 >= tokens.Length) return false;
        index++;
        string first = tokens[index];
        if (first.Equals("cover", StringComparison.OrdinalIgnoreCase) || first.Equals("contain", StringComparison.OrdinalIgnoreCase))
        {
            layer = layer with { SizeMode = first.Equals("cover", StringComparison.OrdinalIgnoreCase) ? BackgroundSizeMode.Cover : BackgroundSizeMode.Contain, SizeX = Length.Auto, SizeY = Length.Auto };
            return true;
        }
        if (!TryParseAxis(first, context, out Length x)) return false;
        Length y = Length.Auto;
        if (index + 1 < tokens.Length && IsContinuation(tokens[index + 1], context) && !TryParseAxis(tokens[++index], context, out y)) return false;
        layer = layer with { SizeMode = x.IsAuto && y.IsAuto ? BackgroundSizeMode.Auto : BackgroundSizeMode.Explicit, SizeX = x, SizeY = y };
        return true;
    }

    /// <summary>Reports whether a token can be the second size value after the slash.</summary>
    public static bool IsContinuation(string token, in ValueContext context)
    {
        if (token.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
        if (BackgroundRepeatParser.IsKeyword(token)) return false;
        if (CssImageParser.IsImageToken(token)) return false;
        if (ColorParser.TryParse(token, context, out _)) return false;
        return LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out _);
    }
}
