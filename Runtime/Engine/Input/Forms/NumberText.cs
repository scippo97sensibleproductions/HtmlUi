#nullable enable
using System;
using System.Globalization;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>What can be typed into a number field, and what becomes of it when the field is left.</summary>
internal static class NumberText
{
    /// <summary>True for a number and for the beginning of one, such as "-" or "1.".</summary>
    public static bool IsStart(string text)
    {
        int digits = text.StartsWith('-') ? 1 : 0;
        int point = text.IndexOf('.', digits);
        for (int i = digits; i < text.Length; i++)
            if (i != point && !char.IsAsciiDigit(text[i])) return false;
        return true;
    }

    /// <summary>The number inside the min and max of the field, or nothing when it was never finished.</summary>
    /// <remarks>Bounds are normalized the way <see cref="RangeValue"/> does: a max below the min counts as the min.</remarks>
    public static string Finish(Element field, string text)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) || !double.IsFinite(number)) return "";
        double min = FormControls.NumberOf(field, "min") ?? double.MinValue;
        double max = Math.Max(FormControls.NumberOf(field, "max") ?? number, min);
        double inside = Math.Clamp(number, min, max);
        return inside == number ? text : inside.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
