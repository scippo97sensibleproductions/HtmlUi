#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Parses <c>filter: none | brightness(...) contrast(...) ...</c>, keeping identity amounts out.</summary>
internal static class FilterParser
{
    /// <summary>Parses the function list; an unknown function or amount refuses the whole value.</summary>
    public static bool TryParse(string text, in ValueContext context, out CssFilters filters)
    {
        filters = CssFilters.None;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        string[] tokens = TopLevelSplit.Tokens(t);
        if (tokens.Length == 0) return false;
        var list = new List<CssFilterOperation>();
        foreach (string token in tokens)
        {
            if (!TryParseOne(token, context, out CssFilterOperation filter)) return false;
            if (IsIdentity(filter)) continue;
            list.Add(filter);
        }
        filters = new CssFilters([.. list]);
        return true;
    }

    private static bool IsIdentity(CssFilterOperation filter) => filter.Kind switch
    {
        FilterKind.Brightness or FilterKind.Contrast or FilterKind.Saturate or FilterKind.Opacity => filter.Amount == 1f,
        FilterKind.Grayscale or FilterKind.Invert or FilterKind.Sepia or FilterKind.Blur => filter.Amount == 0f,
        _ => false,
    };

    private static bool TryParseOne(string token, in ValueContext context, out CssFilterOperation filter)
    {
        filter = default;
        if (!ValueTokenizer.TryGetFunctionArgs(token, out string name, out string args)) return false;
        string value = args.Trim();
        if (name.Equals("brightness", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float b) && Amount(FilterKind.Brightness, Math.Max(0f, b), out filter);
        if (name.Equals("contrast", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float c) && Amount(FilterKind.Contrast, Math.Max(0f, c), out filter);
        if (name.Equals("grayscale", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float g) && Amount(FilterKind.Grayscale, Math.Clamp(g, 0f, 1f), out filter);
        if (name.Equals("saturate", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float s) && Amount(FilterKind.Saturate, Math.Max(0f, s), out filter);
        if (name.Equals("invert", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float v) && Amount(FilterKind.Invert, Math.Clamp(v, 0f, 1f), out filter);
        if (name.Equals("opacity", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float o) && Amount(FilterKind.Opacity, Math.Clamp(o, 0f, 1f), out filter);
        if (name.Equals("sepia", StringComparison.OrdinalIgnoreCase))
            return TryAmount(value, out float e) && Amount(FilterKind.Sepia, Math.Clamp(e, 0f, 1f), out filter);
        if (name.Equals("blur", StringComparison.OrdinalIgnoreCase))
            return LengthParser.TryParse(value, context, LengthKeywords.Nothing, allowPercent: false, out Length radius)
                && radius.Kind == LengthKind.Value && Amount(FilterKind.Blur, Math.Max(0f, radius.Resolve(0f, 0f)), out filter);
        return false;

        static bool Amount(FilterKind kind, float amount, out CssFilterOperation result)
        {
            result = new CssFilterOperation(kind, amount);
            return true;
        }
    }

    /// <summary>A number, or a percentage as a fraction.</summary>
    private static bool TryAmount(string text, out float amount)
    {
        amount = 0f;
        string t = text.Trim();
        if (t.EndsWith('%'))
        {
            if (!ValueTokenizer.TryParseWholeNumber(t[..^1], out float percent)) return false;
            amount = percent / 100f;
            return float.IsFinite(amount);
        }
        return ValueTokenizer.TryParseWholeNumber(t, out amount) && float.IsFinite(amount);
    }
}
