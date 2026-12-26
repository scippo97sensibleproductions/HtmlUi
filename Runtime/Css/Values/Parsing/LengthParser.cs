#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses CSS lengths into the px-plus-percent form layout needs, resolving relative units once here.</summary>
internal static class LengthParser
{
    /// <summary>Parses a length token, with the words and percentages the property takes.</summary>
    public static bool TryParse(string text, in ValueContext context, LengthKeywords keywords, bool allowPercent, out Length result)
    {
        result = Length.Zero;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        string lower = t.ToLowerInvariant();
        if (KindOf(lower, keywords) is { } kind) { result = new Length(kind, 0f, 0f); return true; }
        if (lower.StartsWith("calc(", StringComparison.Ordinal))
        {
            if (!ValueTokenizer.TryGetFunctionArgs(t, out _, out string args)) return false;
            if (!CalcParser.TryEvaluate(args, context, out Length calc)) return false;
            if (calc.Percent != 0f && !allowPercent) return false;
            result = calc;
            return float.IsFinite(calc.Px) && float.IsFinite(calc.Percent);
        }
        if (!ValueTokenizer.TryReadDimension(t, out float number, out string unit)) return false;
        // A bare zero is the only unitless length CSS accepts.
        if (unit.Length == 0) return number == 0f;
        if (unit == "%")
        {
            result = Length.FromPercent(number);
            return allowPercent;
        }
        if (!TryUnitFactor(unit, context, out float factor)) return false;
        float px = number * factor;
        if (!float.IsFinite(px)) return false;
        result = Length.FromPx(px);
        return true;
    }

    private static LengthKind? KindOf(string word, LengthKeywords allowed) => word switch
    {
        "auto" when allowed.HasFlag(LengthKeywords.Auto) => LengthKind.Auto,
        "min-content" when allowed.HasFlag(LengthKeywords.ContentSizes) => LengthKind.MinContent,
        "max-content" when allowed.HasFlag(LengthKeywords.ContentSizes) => LengthKind.MaxContent,
        "fit-content" when allowed.HasFlag(LengthKeywords.ContentSizes) => LengthKind.FitContent,
        _ => null,
    };

    /// <summary>Parses a plain CSS number, rejecting named infinities.</summary>
    public static bool TryParseNumber(string text, out float value)
    {
        return ValueTokenizer.TryParseWholeNumber(text, out value);
    }

    /// <summary>Parses an angle into degrees; a bare zero is allowed as in CSS.</summary>
    public static bool TryParseAngle(string text, out float degrees)
    {
        degrees = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!ValueTokenizer.TryReadDimension(text, out float number, out string unit)) return false;
        if (unit.Length == 0) return number == 0f;
        degrees = unit.ToLowerInvariant() switch
        {
            "deg" => number,
            "grad" => number * 0.9f,
            "rad" => number * (180f / (float)Math.PI),
            "turn" => number * 360f,
            _ => float.NaN,
        };
        return float.IsFinite(degrees);
    }

    /// <summary>Parses a time into seconds; a bare number is not a time in CSS.</summary>
    public static bool TryParseTime(string text, out float seconds)
    {
        seconds = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!ValueTokenizer.TryReadDimension(text, out float number, out string unit)) return false;
        seconds = unit.ToLowerInvariant() switch
        {
            "s" => number,
            "ms" => number / 1000f,
            _ => float.NaN,
        };
        return float.IsFinite(seconds);
    }

    /// <summary>Returns the px factor for a length unit under the given context.</summary>
    public static bool TryUnitFactor(string unit, in ValueContext context, out float factor)
    {
        factor = unit.ToLowerInvariant() switch
        {
            "px" => 1f,
            "em" => context.FontSize,
            "rem" => context.RootFontSize,
            "vw" => context.ViewportWidth / 100f,
            "vh" => context.ViewportHeight / 100f,
            "vmin" => Math.Min(context.ViewportWidth, context.ViewportHeight) / 100f,
            "vmax" => Math.Max(context.ViewportWidth, context.ViewportHeight) / 100f,
            _ => float.NaN,
        };
        return float.IsFinite(factor);
    }

    /// <summary>Reports whether the token looks like a number, time, angle or length start, for token classification.</summary>
    public static bool LooksNumeric(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var span = text.Trim().AsSpan();
        int i = 0;
        if (span[i] == '+' || span[i] == '-') i++;
        if (i >= span.Length) return false;
        return char.IsAsciiDigit(span[i]) || span[i] == '.';
    }
}
