#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>
/// Parses <c>clip-path: none | polygon(...) | circle(...) | ellipse(...) | inset(...)</c>.
/// Fill-rule keywords and the remaining basic shapes (rect, xywh, path, url) are refused: the caller
/// reports the value as invalid instead of silently ignoring it.
/// </summary>
internal static class ClipPathParser
{
    /// <summary><c>none</c>, a polygon of at least three points, or a circle, ellipse or inset with an optional centre.</summary>
    public static bool TryParse(string text, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string trimmed = text.Trim();
        if (trimmed.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        if (!ValueTokenizer.TryGetFunctionArgs(trimmed, out string name, out string args)) return false;
        return name switch
        {
            var n when n.Equals("polygon", StringComparison.OrdinalIgnoreCase) => TryParsePolygon(args, context, out value),
            var n when n.Equals("circle", StringComparison.OrdinalIgnoreCase) => TryParseCircle(args, context, out value),
            var n when n.Equals("ellipse", StringComparison.OrdinalIgnoreCase) => TryParseEllipse(args, context, out value),
            var n when n.Equals("inset", StringComparison.OrdinalIgnoreCase) => TryParseInset(args, context, out value),
            _ => false,
        };
    }

    private static bool TryParsePolygon(string args, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        if (!TrySplitTopLevel(args, out string[] parts) || parts.Length < 3) return false;
        var points = new ClipPathPoint[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            string[] tokens = TopLevelSplit.Tokens(parts[i]);
            if (tokens.Length != 2) return false;
            if (!TryPointLength(tokens[0], context, out Length x) || !TryPointLength(tokens[1], context, out Length y)) return false;
            points[i] = new ClipPathPoint(x, y);
        }
        value = new ClipPathValue([.. points]);
        return true;
    }

    /// <summary>circle(radius [at x y])</summary>
    private static bool TryParseCircle(string args, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        string[] tokens = TopLevelSplit.Tokens(args);
        if (!TrySplitCenter(tokens, out string[] shapeTokens, out string[] centerTokens)) return false;
        if (shapeTokens.Length != 1 || !TryPointLength(shapeTokens[0], context, out Length radius)) return false;
        if (!TryCenter(centerTokens, context, out ClipPathPoint center)) return false;
        value = new ClipPathValue(1, [radius], center);
        return true;
    }

    /// <summary>ellipse(rx ry [at x y])</summary>
    private static bool TryParseEllipse(string args, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        string[] tokens = TopLevelSplit.Tokens(args);
        if (!TrySplitCenter(tokens, out string[] shapeTokens, out string[] centerTokens)) return false;
        if (shapeTokens.Length != 2
            || !TryPointLength(shapeTokens[0], context, out Length rx)
            || !TryPointLength(shapeTokens[1], context, out Length ry)) return false;
        if (!TryCenter(centerTokens, context, out ClipPathPoint center)) return false;
        value = new ClipPathValue(2, [rx, ry], center);
        return true;
    }

    /// <summary>inset(top [right [bottom [left]]]) with the usual shorthand repetition.</summary>
    private static bool TryParseInset(string args, in ValueContext context, out ClipPathValue value)
    {
        value = ClipPathValue.None;
        string[] tokens = TopLevelSplit.Tokens(args);
        if (tokens.Length is < 1 or > 4) return false;
        var lengths = new Length[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
            if (!TryPointLength(tokens[i], context, out lengths[i])) return false;
        Length top = lengths[0];
        Length right = tokens.Length > 1 ? lengths[1] : top;
        Length bottom = tokens.Length > 2 ? lengths[2] : top;
        Length left = tokens.Length > 3 ? lengths[3] : right;
        value = new ClipPathValue(3, [top, right, bottom, left], default);
        return true;
    }

    /// <summary>Splits "shape... at x y" into its two token groups.</summary>
    private static bool TrySplitCenter(string[] tokens, out string[] shapeTokens, out string[] centerTokens)
    {
        shapeTokens = tokens;
        centerTokens = [];
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!tokens[i].Equals("at", StringComparison.OrdinalIgnoreCase)) continue;
            shapeTokens = tokens[..i];
            centerTokens = tokens[(i + 1)..];
            return centerTokens.Length == 2;
        }
        return true;
    }

    /// <summary>The optional centre: two lengths, a percentage pair, or centre keywords; default 50% 50%.</summary>
    private static bool TryCenter(string[] tokens, in ValueContext context, out ClipPathPoint center)
    {
        center = new ClipPathPoint(Length.FromPercent(50f), Length.FromPercent(50f));
        if (tokens.Length == 0) return true;
        if (tokens.Length != 2) return false;
        if (!TryCenterAxis(tokens[0], horizontal: true, context, out Length x)) return false;
        if (!TryCenterAxis(tokens[1], horizontal: false, context, out Length y)) return false;
        center = new ClipPathPoint(x, y);
        return true;
    }

    private static bool TryCenterAxis(string token, bool horizontal, in ValueContext context, out Length value)
    {
        value = Length.Zero;
        if (token.Equals("left", StringComparison.OrdinalIgnoreCase) || token.Equals("top", StringComparison.OrdinalIgnoreCase)) { value = Length.Zero; return true; }
        if (token.Equals("right", StringComparison.OrdinalIgnoreCase) || token.Equals("bottom", StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(100f); return true; }
        if (token.Equals("center", StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(50f); return true; }
        return TryPointLength(token, context, out value);
    }

    private static bool TryPointLength(string token, in ValueContext context, out Length length)
        => LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out length) && length.Kind == LengthKind.Value;

    /// <summary>Splits on top-level commas; a fill-rule keyword or an empty piece simply fails above.</summary>
    private static bool TrySplitTopLevel(string args, out string[] parts) => TopLevelSplit.TrySplit(args, ',', out parts);
}
