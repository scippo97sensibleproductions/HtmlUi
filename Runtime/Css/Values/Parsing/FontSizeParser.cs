#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses a font size for font-size and the font shorthand.</summary>
internal static class FontSizeParser
{
    private const float MaxFontSize = 100000f;

    /// <summary>Parses a keyword, length or percentage into px; em and percent refer to the size in the context.</summary>
    public static bool TryParse(string text, in ValueContext context, out float size)
    {
        string token = text.Trim();
        if (token.Equals("xx-small", StringComparison.OrdinalIgnoreCase)) size = 9f;
        else if (token.Equals("x-small", StringComparison.OrdinalIgnoreCase)) size = 10f;
        else if (token.Equals("small", StringComparison.OrdinalIgnoreCase)) size = 13f;
        else if (token.Equals("medium", StringComparison.OrdinalIgnoreCase)) size = 16f;
        else if (token.Equals("large", StringComparison.OrdinalIgnoreCase)) size = 18f;
        else if (token.Equals("x-large", StringComparison.OrdinalIgnoreCase)) size = 24f;
        else if (token.Equals("xx-large", StringComparison.OrdinalIgnoreCase)) size = 32f;
        else if (token.Equals("smaller", StringComparison.OrdinalIgnoreCase)) size = context.FontSize / 1.2f;
        else if (token.Equals("larger", StringComparison.OrdinalIgnoreCase)) size = context.FontSize * 1.2f;
        else size = float.NaN;
        if (float.IsNaN(size))
        {
            if (!LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out Length length) || length.Kind != LengthKind.Value) return false;
            size = length.Px + length.Percent / 100f * context.FontSize;
        }
        if (!float.IsFinite(size) || size < 0f) return false;
        size = Math.Min(size, MaxFontSize);
        return true;
    }
}
