#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses a line-height token against the font size it belongs to, keeping factors as factors.</summary>
internal static class LineHeightParser
{
    /// <summary>Parses a line-height token; "normal" stays normal, a bare number stays a factor, everything else becomes px.</summary>
    public static bool TryParse(string token, in ValueContext context, float fontSize, out LineHeight value)
    {
        value = LineHeight.Normal;
        if (string.IsNullOrWhiteSpace(token) || !float.IsFinite(fontSize) || fontSize < 0f) return false;
        string text = token.Trim();
        if (text.Equals("normal", StringComparison.OrdinalIgnoreCase)) return true;
        if (LengthParser.TryParseNumber(text, out float factor))
        {
            if (factor < 0f || !float.IsFinite(factor)) return false;
            // A unitless factor must stay a factor so descendant font sizes scale it.
            value = new LineHeight(null, factor);
            return true;
        }
        if (text.EndsWith("em", StringComparison.OrdinalIgnoreCase) && !text.EndsWith("rem", StringComparison.OrdinalIgnoreCase)
            && LengthParser.TryParseNumber(text[..^2], out float ownEms))
        {
            if (ownEms < 0f || !float.IsFinite(ownEms)) return false;
            float emPx = ownEms * fontSize;
            if (!float.IsFinite(emPx)) return false;
            value = new LineHeight(emPx, null);
            return true;
        }
        if (!LengthParser.TryParse(text, context, LengthKeywords.Nothing, true, out Length length)) return false;
        if (length.Kind != LengthKind.Value) return false;
        float px = length.Px + length.Percent / 100f * fontSize;
        if (!float.IsFinite(px) || px < 0f) return false;
        value = new LineHeight(px, null);
        return true;
    }
}
