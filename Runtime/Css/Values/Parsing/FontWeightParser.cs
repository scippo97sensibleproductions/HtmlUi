#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses a font weight for font-weight, the font shorthand and @font-face.</summary>
internal static class FontWeightParser
{
    /// <summary>Parses normal, bold or a whole number from 1 to 1000. bolder and lighter are not supported.</summary>
    public static bool TryParse(string text, out int weight)
    {
        string token = text?.Trim() ?? "";
        weight = 0;
        if (token.Equals("normal", StringComparison.OrdinalIgnoreCase)) weight = 400;
        else if (token.Equals("bold", StringComparison.OrdinalIgnoreCase)) weight = 700;
        if (weight != 0) return true;
        if (!LengthParser.TryParseNumber(token, out float value) || value is < 1f or > 1000f || value != (int)value) return false;
        weight = (int)value;
        return true;
    }
}
