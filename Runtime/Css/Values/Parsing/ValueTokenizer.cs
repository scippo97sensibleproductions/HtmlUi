#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Css;

/// <summary>Low-level span scans shared by every value parser so numbers, idents and strings are read one way.</summary>
internal static class ValueTokenizer
{
    /// <summary>Skips CSS whitespace starting at the given index.</summary>
    public static int SkipWhitespace(ReadOnlySpan<char> text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
        return index;
    }

    /// <summary>Reads a CSS number (sign, decimals, exponent) and returns the index just past it.</summary>
    public static bool TryReadNumber(ReadOnlySpan<char> text, int start, out float value, out int end)
    {
        value = 0f;
        end = start;
        int i = start;
        if (i < text.Length && (text[i] == '+' || text[i] == '-')) i++;
        bool digits = false;
        while (i < text.Length && char.IsAsciiDigit(text[i])) { digits = true; i++; }
        if (i < text.Length && text[i] == '.')
        {
            int j = i + 1;
            bool frac = false;
            while (j < text.Length && char.IsAsciiDigit(text[j])) { frac = true; j++; }
            if (digits || frac) { digits = digits || frac; i = j; }
        }
        if (!digits) return false;
        if (i < text.Length && (text[i] == 'e' || text[i] == 'E'))
        {
            int j = i + 1;
            if (j < text.Length && (text[j] == '+' || text[j] == '-')) j++;
            bool expDigits = false;
            while (j < text.Length && char.IsAsciiDigit(text[j])) { expDigits = true; j++; }
            if (expDigits) i = j;
        }
        if (!float.TryParse(text.Slice(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return false;
        end = i;
        return true;
    }

    /// <summary>Reads an identifier run such as a unit or keyword.</summary>
    public static bool TryReadIdentifier(ReadOnlySpan<char> text, int start, out string identifier, out int end)
    {
        identifier = string.Empty;
        end = start;
        int i = start;
        while (i < text.Length && IsIdentChar(text[i])) i++;
        if (i == start) return false;
        identifier = text.Slice(start, i - start).ToString();
        end = i;
        return true;
    }

    /// <summary>Reports whether a character may appear inside a CSS identifier.</summary>
    public static bool IsIdentChar(char c) => char.IsLetterOrDigit(c) || c is '-' or '_' or >= '\u0080';

    /// <summary>Parses a whole token as a number; the names of infinity and not-a-number are none.</summary>
    public static bool TryParseWholeNumber(string text, out float value)
        => TryReadDimension(text, out value, out string unit) && unit.Length == 0;

    /// <summary>Parses a whole token as a number with an optional unit, which may be "%".</summary>
    public static bool TryReadDimension(string text, out float value, out string unit)
    {
        value = 0f;
        unit = "";
        var token = text.AsSpan().Trim();
        if (!TryReadNumber(token, 0, out value, out int end) || !float.IsFinite(value)) return false;
        if (end == token.Length) return true;
        unit = "%";
        if (token[end] == '%') return end + 1 == token.Length;
        return TryReadIdentifier(token, end, out unit, out end) && end == token.Length;
    }

    /// <summary>Splits a function token into its name and the text between its outermost parentheses.</summary>
    public static bool TryGetFunctionArgs(string token, out string name, out string args)
    {
        name = string.Empty;
        args = string.Empty;
        string t = token?.Trim() ?? "";
        int open = t.IndexOf('(', StringComparison.Ordinal);
        if (open <= 0) return false;
        var reader = new StyleTextReader(t, open);
        while (reader.MoveNext())
            if (reader.Depth == 0 && reader.Current == ')' && reader.End != t.Length) return false;
        if (!reader.IsBalanced || t[^1] != ')') return false;
        name = ToLowerAscii(t[..open].Trim());
        args = t[(open + 1)..^1];
        return true;
    }

    // Function names are ASCII keywords; fold A-Z by hand so no locale enters the name (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    /// <summary>Removes one pair of matching quotes and decodes the escapes between them.</summary>
    public static bool TryUnquote(string text, out string unquoted)
    {
        unquoted = string.Empty;
        if (string.IsNullOrEmpty(text)) return false;
        string t = text.Trim();
        if (t.Length < 2) return false;
        char q = t[0];
        if ((q != '"' && q != '\'') || t[t.Length - 1] != q) return false;
        unquoted = CssScanner.DecodeEscapes(t[1..^1]);
        return true;
    }
}
