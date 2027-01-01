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
        if (KindOf(t, keywords) is { } kind) { result = new Length(kind, 0f, 0f); return true; }
        if (t.StartsWith("calc(", StringComparison.OrdinalIgnoreCase))
        {
            if (!ValueTokenizer.TryGetFunctionArgs(t, out _, out string args)) return false;
            if (!CalcParser.TryEvaluate(args, context, out Length calc)) return false;
            if (calc.Percent != 0f && !allowPercent) return false;
            result = calc;
            return float.IsFinite(calc.Px) && float.IsFinite(calc.Percent);
        }
        if (t.StartsWith("min(", StringComparison.OrdinalIgnoreCase)
            || t.StartsWith("max(", StringComparison.OrdinalIgnoreCase)
            || t.StartsWith("clamp(", StringComparison.OrdinalIgnoreCase))
        {
            if (!CalcParser.TryEvaluateWhole(t, context, out Length calc)) return false;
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

    private static LengthKind? KindOf(string word, LengthKeywords allowed)
    {
        if (word.Equals("auto", StringComparison.OrdinalIgnoreCase) && allowed.HasFlag(LengthKeywords.Auto)) return LengthKind.Auto;
        if (word.Equals("min-content", StringComparison.OrdinalIgnoreCase) && allowed.HasFlag(LengthKeywords.ContentSizes)) return LengthKind.MinContent;
        if (word.Equals("max-content", StringComparison.OrdinalIgnoreCase) && allowed.HasFlag(LengthKeywords.ContentSizes)) return LengthKind.MaxContent;
        if (word.Equals("fit-content", StringComparison.OrdinalIgnoreCase) && allowed.HasFlag(LengthKeywords.ContentSizes)) return LengthKind.FitContent;
        return null;
    }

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
        if (unit.Equals("deg", StringComparison.OrdinalIgnoreCase)) degrees = number;
        else if (unit.Equals("grad", StringComparison.OrdinalIgnoreCase)) degrees = number * 0.9f;
        else if (unit.Equals("rad", StringComparison.OrdinalIgnoreCase)) degrees = number * (180f / (float)Math.PI);
        else if (unit.Equals("turn", StringComparison.OrdinalIgnoreCase)) degrees = number * 360f;
        else degrees = float.NaN;
        return float.IsFinite(degrees);
    }

    /// <summary>Parses a time into seconds; a bare number is not a time in CSS.</summary>
    public static bool TryParseTime(string text, out float seconds)
    {
        seconds = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!ValueTokenizer.TryReadDimension(text, out float number, out string unit)) return false;
        if (unit.Equals("s", StringComparison.OrdinalIgnoreCase)) seconds = number;
        else if (unit.Equals("ms", StringComparison.OrdinalIgnoreCase)) seconds = number / 1000f;
        else seconds = float.NaN;
        return float.IsFinite(seconds);
    }

    /// <summary>Returns the px factor for a length unit under the given context.</summary>
    public static bool TryUnitFactor(string unit, in ValueContext context, out float factor)
    {
        if (unit.Equals("px", StringComparison.OrdinalIgnoreCase)) factor = 1f;
        else if (unit.Equals("em", StringComparison.OrdinalIgnoreCase)) factor = context.FontSize;
        else if (unit.Equals("rem", StringComparison.OrdinalIgnoreCase)) factor = context.RootFontSize;
        else if (unit.Equals("vw", StringComparison.OrdinalIgnoreCase)) factor = context.ViewportWidth / 100f;
        else if (unit.Equals("vh", StringComparison.OrdinalIgnoreCase)) factor = context.ViewportHeight / 100f;
        else if (unit.Equals("vmin", StringComparison.OrdinalIgnoreCase)) factor = Math.Min(context.ViewportWidth, context.ViewportHeight) / 100f;
        else if (unit.Equals("vmax", StringComparison.OrdinalIgnoreCase)) factor = Math.Max(context.ViewportWidth, context.ViewportHeight) / 100f;
        else factor = float.NaN;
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
