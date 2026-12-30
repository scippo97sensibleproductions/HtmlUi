#nullable enable
namespace HtmlUi.Css;

/// <summary>Parses one to four position values with keyword offsets so backgrounds, gradients and origins agree.</summary>
internal static class PositionParser
{
    /// <summary>Parses a position from its whitespace tokens (1-4 values, keywords or lengths).</summary>
    public static bool TryParse(string[] tokens, in ValueContext context, out Length x, out Length y)
    {
        x = Length.Zero;
        y = Length.Zero;
        if (tokens.Length == 0) return false;
        if (tokens.Length == 1) return TryParseSingle(tokens[0], context, out x, out y);
        if (tokens.Length == 2) return TryParsePair(tokens, context, out x, out y);
        if (tokens.Length == 3 || tokens.Length == 4) return TryParseOffset(tokens, context, out x, out y);
        return false;
    }

    /// <summary>Parses a position string into its tokens first, for single-value callers.</summary>
    public static bool TryParse(string text, in ValueContext context, out Length x, out Length y)
    {
        x = Length.Zero;
        y = Length.Zero;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return TryParse(TopLevelSplit.Tokens(text), context, out x, out y);
    }

    /// <summary>Reports whether a token is a position keyword.</summary>
    public static bool IsKeyword(string token) =>
        "left".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "right".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "top".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "bottom".Equals(token, System.StringComparison.OrdinalIgnoreCase)
        || "center".Equals(token, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>One token: a keyword sets its axis (the other stays centred), a length is x.</summary>
    private static bool TryParseSingle(string token, in ValueContext context, out Length x, out Length y)
    {
        x = Length.FromPercent(50f);
        y = Length.FromPercent(50f);
        if (token.Equals("left", System.StringComparison.OrdinalIgnoreCase)) { x = Length.FromPercent(0f); return true; }
        if (token.Equals("right", System.StringComparison.OrdinalIgnoreCase)) { x = Length.FromPercent(100f); return true; }
        if (token.Equals("top", System.StringComparison.OrdinalIgnoreCase)) { y = Length.FromPercent(0f); return true; }
        if (token.Equals("bottom", System.StringComparison.OrdinalIgnoreCase)) { y = Length.FromPercent(100f); return true; }
        if (token.Equals("center", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (!LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out x) || x.Kind != LengthKind.Value) return false;
        return true;
    }

    /// <summary>Two tokens: a horizontal keyword claims x wherever it sits; a leading length stays x.</summary>
    private static bool TryParsePair(string[] tokens, in ValueContext context, out Length x, out Length y)
    {
        x = Length.FromPercent(50f);
        y = Length.FromPercent(50f);
        string a = tokens[0];
        string b = tokens[1];
        // Two keywords are valid exactly when they do not both name the same axis; a length first stays x.
        bool aIsKeyword = IsKeyword(tokens[0]);
        if (!aIsKeyword && (b.Equals("left", System.StringComparison.OrdinalIgnoreCase) || b.Equals("right", System.StringComparison.OrdinalIgnoreCase))) return false;
        bool aHorizontal = a.Equals("left", System.StringComparison.OrdinalIgnoreCase) || a.Equals("right", System.StringComparison.OrdinalIgnoreCase);
        bool bHorizontal = b.Equals("left", System.StringComparison.OrdinalIgnoreCase) || b.Equals("right", System.StringComparison.OrdinalIgnoreCase);
        bool aVertical = a.Equals("top", System.StringComparison.OrdinalIgnoreCase) || a.Equals("bottom", System.StringComparison.OrdinalIgnoreCase);
        bool bVertical = b.Equals("top", System.StringComparison.OrdinalIgnoreCase) || b.Equals("bottom", System.StringComparison.OrdinalIgnoreCase);
        if (aHorizontal && bHorizontal) return false;
        if (aVertical && bVertical) return false;
        if (bHorizontal || aVertical)
        {
            // A horizontal keyword names x wherever it sits; the other token names y.
            if (aVertical)
            {
                if (!TryAxisValue(tokens[0], false, context, out y)) return false;
                if (!TryAxisValue(tokens[1], true, context, out x)) return false;
                return true;
            }
            if (!TryAxisValue(tokens[1], true, context, out x)) return false;
            if (!TryAxisValue(tokens[0], false, context, out y)) return false;
            return true;
        }
        if (!TryAxisValue(tokens[0], true, context, out x)) return false;
        if (!TryAxisValue(tokens[1], false, context, out y)) return false;
        return true;
    }

    /// <summary>A keyword or length for one axis; the other axis's keywords are refused.</summary>
    private static bool TryAxisValue(string token, bool horizontal, in ValueContext context, out Length value)
    {
        value = Length.FromPercent(50f);
        if (horizontal)
        {
            if (token.Equals("left", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(0f); return true; }
            if (token.Equals("right", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(100f); return true; }
            if (token.Equals("center", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(50f); return true; }
            if (token.Equals("top", System.StringComparison.OrdinalIgnoreCase) || token.Equals("bottom", System.StringComparison.OrdinalIgnoreCase)) return false;
        }
        else
        {
            if (token.Equals("top", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(0f); return true; }
            if (token.Equals("bottom", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(100f); return true; }
            if (token.Equals("center", System.StringComparison.OrdinalIgnoreCase)) { value = Length.FromPercent(50f); return true; }
            if (token.Equals("left", System.StringComparison.OrdinalIgnoreCase) || token.Equals("right", System.StringComparison.OrdinalIgnoreCase)) return false;
        }
        return LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out value) && value.Kind == LengthKind.Value;
    }

    /// <summary>Three/four tokens: edge keywords with optional offset lengths (right/bottom subtract).</summary>
    private static bool TryParseOffset(string[] tokens, in ValueContext context, out Length x, out Length y)
    {
        x = Length.FromPercent(50f);
        y = Length.FromPercent(50f);
        bool xDone = false;
        bool yDone = false;
        int i = 0;
        while (i < tokens.Length)
        {
            string lt = tokens[i];
            bool isHorizontal = lt.Equals("left", System.StringComparison.OrdinalIgnoreCase) || lt.Equals("right", System.StringComparison.OrdinalIgnoreCase);
            bool isVertical = lt.Equals("top", System.StringComparison.OrdinalIgnoreCase) || lt.Equals("bottom", System.StringComparison.OrdinalIgnoreCase);
            if (!isHorizontal && !isVertical) return false;
            Length combined = Anchor(lt);
            if (i + 1 < tokens.Length && !IsKeyword(tokens[i + 1]))
            {
                if (!LengthParser.TryParse(tokens[i + 1], context, LengthKeywords.Nothing, true, out Length offset) || offset.Kind != LengthKind.Value) return false;
                bool fromEnd = lt.Equals("right", System.StringComparison.OrdinalIgnoreCase) || lt.Equals("bottom", System.StringComparison.OrdinalIgnoreCase);
                combined = new Length(LengthKind.Value, combined.Px + (fromEnd ? -offset.Px : offset.Px), combined.Percent + (fromEnd ? -offset.Percent : offset.Percent));
                i += 2;
            }
            else
            {
                i += 1;
            }
            if (isHorizontal)
            {
                if (xDone) return false;
                x = combined;
                xDone = true;
            }
            else
            {
                if (yDone) return false;
                y = combined;
                yDone = true;
            }
        }
        if (!xDone && !yDone) return false;
        return true;
    }

    private static Length Anchor(string keyword) => keyword switch
    {
        "left" or "top" => Length.FromPercent(0f),
        "right" or "bottom" => Length.FromPercent(100f),
        _ => Length.FromPercent(50f),
    };
}
