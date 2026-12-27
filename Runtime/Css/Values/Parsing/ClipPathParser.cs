#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>
/// Parses <c>clip-path: none | polygon(...)</c>. Fill-rule keywords and the other basic shapes
/// (circle, ellipse, inset, rect, xywh, path, url) are refused: the caller reports the value as
/// invalid and names <c>polygon()</c> as the supported form, instead of silently ignoring it.
/// </summary>
internal static class ClipPathParser
{
    /// <summary><c>none</c> or <c>polygon(x y, ...)</c> with at least three points.</summary>
    public static bool TryParse(string text, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string trimmed = text.Trim();
        if (trimmed.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        if (!ValueTokenizer.TryGetFunctionArgs(trimmed, out string name, out string args)) return false;
        if (!name.Equals("polygon", StringComparison.OrdinalIgnoreCase)) return false;
        if (!TrySplitTopLevel(args, out string[] parts)) return false;
        if (parts.Length < 3) return false;
        var points = new ClipPathPoint[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            string[] tokens = TopLevelSplit.Tokens(parts[i]);
            if (tokens.Length != 2) return false;
            if (!LengthParser.TryParse(tokens[0], context, LengthKeywords.Nothing, true, out Length x) || x.Kind != LengthKind.Value) return false;
            if (!LengthParser.TryParse(tokens[1], context, LengthKeywords.Nothing, true, out Length y) || y.Kind != LengthKind.Value) return false;
            points[i] = new ClipPathPoint(x, y);
        }
        value = new ClipPathValue([.. points]);
        return true;
    }

    /// <summary>Splits on top-level commas; a fill-rule keyword or an empty piece simply fails below.</summary>
    private static bool TrySplitTopLevel(string args, out string[] parts) => TopLevelSplit.TrySplit(args, ',', out parts);
}
