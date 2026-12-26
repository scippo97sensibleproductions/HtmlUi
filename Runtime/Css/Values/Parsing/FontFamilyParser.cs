#nullable enable
using System.Collections.Immutable;
namespace HtmlUi.Css;

/// <summary>Parses a font-family list for font-family and the font shorthand.</summary>
internal static class FontFamilyParser
{
    /// <summary>Parses a comma list of names and removes their quotes.</summary>
    public static bool TryParse(string text, out ImmutableArray<string> families)
    {
        families = [];
        if (!TopLevelSplit.TrySplit(text, ',', out string[] parts)) return false;
        for (int i = 0; i < parts.Length; i++)
        {
            if (ValueTokenizer.TryUnquote(parts[i], out string unquoted)) parts[i] = unquoted;
            if (!IsName(parts[i])) return false;
        }
        families = [.. parts];
        return true;
    }

    /// <summary>True when a family name is only identifier characters and spaces.</summary>
    private static bool IsName(string name)
    {
        foreach (char c in name)
            if (!ValueTokenizer.IsIdentChar(c) && c != ' ') return false;
        return name.Length > 0;
    }
}
