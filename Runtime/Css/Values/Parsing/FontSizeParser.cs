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
        string token = text.Trim().ToLowerInvariant();
        size = token switch
        {
            "xx-small" => 9f,
            "x-small" => 10f,
            "small" => 13f,
            "medium" => 16f,
            "large" => 18f,
            "x-large" => 24f,
            "xx-large" => 32f,
            "smaller" => context.FontSize / 1.2f,
            "larger" => context.FontSize * 1.2f,
            _ => float.NaN,
        };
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
