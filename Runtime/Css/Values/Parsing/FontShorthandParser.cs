#nullable enable
using System.Collections.Immutable;
namespace HtmlUi.Css;

/// <summary>Parses the font shorthand that packs style, size, line-height and families together.</summary>
internal static class FontShorthandParser
{
    /// <summary>Parses the font shorthand: style/weight, size[/line-height], families.</summary>
    public static bool TryParse(string text, in ValueContext context, out float fontSize, out LineHeight lineHeight, out int weight, out bool italic, out ImmutableArray<string> families)
    {
        fontSize = 0f;
        lineHeight = LineHeight.Normal;
        weight = 400;
        italic = false;
        families = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!TopLevelSplit.TryTokensWithSlash(text.Trim(), out string[] tokens)) return false;
        if (tokens.Length == 0) return false;
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!FontSizeParser.TryParse(tokens[i], in context, out float size)) continue;
            return TryParseAtSize(tokens, i, size, in context, out fontSize, out lineHeight, out weight, out italic, out families);
        }
        return false;
    }

    /// <summary>Everything from the size token on: optional /line-height, then the families, then the prefix before the size.</summary>
    private static bool TryParseAtSize(string[] tokens, int sizeIndex, float size, in ValueContext context, out float fontSize, out LineHeight lineHeight, out int weight, out bool italic, out ImmutableArray<string> families)
    {
        fontSize = 0f;
        lineHeight = LineHeight.Normal;
        weight = 400;
        italic = false;
        families = [];
        if (size <= 0f || !float.IsFinite(size) || sizeIndex + 1 >= tokens.Length) return false;
        int familyStart = sizeIndex + 1;
        if (familyStart < tokens.Length && tokens[familyStart] == "/")
        {
            if (familyStart + 1 >= tokens.Length) return false;
            if (!LineHeightParser.TryParse(tokens[familyStart + 1], in context, size, out lineHeight)) return false;
            familyStart += 2;
        }
        if (familyStart >= tokens.Length) return false;
        for (int i = familyStart; i < tokens.Length; i++)
            if (LengthParser.TryParseNumber(tokens[i], out _)) return false;
        string familiesText = string.Join(" ", tokens, familyStart, tokens.Length - familyStart);
        if (!FontFamilyParser.TryParse(familiesText, out families)) return false;
        if (!TryParsePrefix(tokens, 0, sizeIndex, ref weight, ref italic)) return false;
        fontSize = size;
        return true;
    }

    /// <summary>Style/weight keywords before the size; <c>normal</c> is a no-op in either slot.</summary>
    private static bool TryParsePrefix(string[] tokens, int start, int end, ref int weight, ref bool italic)
    {
        for (int i = start; i < end; i++)
        {
            string token = tokens[i];
            if (token.Equals("normal", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (token.Equals("italic", System.StringComparison.OrdinalIgnoreCase) || token.Equals("oblique", System.StringComparison.OrdinalIgnoreCase)) { italic = true; continue; }
            if (!FontWeightParser.TryParse(token, out int parsed)) return false;
            weight = parsed;
        }
        return true;
    }
}
