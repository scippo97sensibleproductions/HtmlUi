#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Css;

/// <summary>Value parsers that many properties share, in the form <see cref="Longhand{T}"/> takes.</summary>
internal static class Parse
{
    /// <summary>A plain length or percentage (no keywords).</summary>
    public static bool Length(string text, in ValueContext context, out Length value) => LengthParser.TryParse(text, context, LengthKeywords.Nothing, true, out value);

    /// <summary>A length, percentage or <c>auto</c>.</summary>
    public static bool LengthOrAuto(string text, in ValueContext context, out Length value) => LengthParser.TryParse(text, context, LengthKeywords.Auto, true, out value);

    /// <summary>Width and height: also the sizes that follow from the content.</summary>
    public static bool Size(string text, in ValueContext context, out Length value)
        => LengthParser.TryParse(text, context, LengthKeywords.Auto | LengthKeywords.ContentSizes, true, out value) && !text.AsSpan().TrimStart().StartsWith("-");

    /// <summary>Sizes, paddings and gaps: a plain negative value is an error. calc() may turn out negative and is limited when used.</summary>
    public static bool PositiveLength(string text, in ValueContext context, out Length value)
        => Length(text, context, out value) && !text.AsSpan().TrimStart().StartsWith("-");

    /// <summary>A non-negative length/percentage or <c>auto</c>.</summary>
    public static bool PositiveLengthOrAuto(string text, in ValueContext context, out Length value)
        => LengthOrAuto(text, context, out value) && !text.AsSpan().TrimStart().StartsWith("-");

    /// <summary><c>none</c> or a non-negative length/percentage (for max-width/max-height).</summary>
    public static bool PositiveLengthOrNone(string text, in ValueContext context, out Length value)
    {
        value = Css.Length.None;
        return IsKeyword(text, "none") || PositiveLength(text, context, out value);
    }

    /// <summary>A length without percentages, in px.</summary>
    public static bool Pixels(string text, in ValueContext context, out float value)
    {
        bool ok = LengthParser.TryParse(text, context, LengthKeywords.Nothing, false, out var length) && length.Kind == LengthKind.Value;
        value = length.Px;
        return ok;
    }

    /// <summary>A bare number (no unit, no percentage).</summary>
    public static bool Number(string text, in ValueContext context, out float value) => LengthParser.TryParseNumber(text.Trim(), out value);

    /// <summary>A number that is not negative.</summary>
    public static bool PositiveNumber(string text, in ValueContext context, out float value) => Number(text, context, out value) && value >= 0f;

    /// <summary>An integer with optional sign.</summary>
    public static bool Integer(string text, in ValueContext context, out int value) => int.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    /// <summary>A number or a percentage of 1.</summary>
    public static bool Fraction(string text, in ValueContext context, out float value)
    {
        string trimmed = text.Trim();
        if (!trimmed.EndsWith('%')) return LengthParser.TryParseNumber(trimmed, out value);
        bool ok = LengthParser.TryParseNumber(trimmed[..^1], out value);
        value /= 100f;
        return ok;
    }

    /// <summary>A colour in any supported notation.</summary>
    public static bool Color(string text, in ValueContext context, out Color4 value) => ColorParser.TryParse(text, context, out value);

    /// <summary>True when the trimmed text is exactly this keyword (case-insensitive).</summary>
    public static bool IsKeyword(string text, string keyword) => text.AsSpan().Trim().Equals(keyword, StringComparison.OrdinalIgnoreCase);
}
