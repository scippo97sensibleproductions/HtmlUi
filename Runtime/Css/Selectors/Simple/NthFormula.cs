#nullable enable
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HtmlUi.Css;

/// <summary>An an+b formula; the only nth grammar, with spaces allowed around the sign.</summary>
internal readonly partial record struct NthFormula(int A, int B)
{
    // an+b with optional spaces around the sign; groups: coefficient, sign, constant.
    [GeneratedRegex(@"^([+-]?[0-9]*)n(?:\s*([+-])\s*([0-9]+))?$", RegexOptions.CultureInvariant)]
    private static partial Regex AnPlusB();

    /// <summary>Tests the formula against a 1-based position.</summary>
    internal bool Matches(int pos)
    {
        if (A == 0) return pos == B;
        long diff = (long)pos - B;
        return A > 0 ? diff >= 0 && diff % A == 0 : diff <= 0 && diff % A == 0;
    }

    /// <summary>Parses trimmed lower-case nth text; numbers too large for int are invalid.</summary>
    internal static bool TryParse(string raw, out NthFormula formula)
    {
        formula = default;
        if (raw == null) return false;
        string t = raw.Trim();
        if (t.Equals("odd", StringComparison.OrdinalIgnoreCase)) { formula = new(2, 1); return true; }
        if (t.Equals("even", StringComparison.OrdinalIgnoreCase)) { formula = new(2, 0); return true; }
        t = ToLowerAscii(t);
        var m = AnPlusB().Match(t);
        if (m.Success)
        {
            if (!TryA(m.Groups[1].Value, out int a)) return false;
            int b = 0;
            if (m.Groups[2].Success && !int.TryParse(m.Groups[2].Value + m.Groups[3].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out b)) return false;
            formula = new NthFormula(a, b);
            return true;
        }
        if (int.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int p))
        {
            formula = new NthFormula(0, p);
            return true;
        }
        return false;
    }

    // The formula's letters are ASCII ("n"); fold A-Z by hand so the text never depends on the locale (CA1308).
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

    /// <summary>The coefficient: empty/<c>+</c> is 1, <c>-</c> is -1, otherwise the written integer.</summary>
    private static bool TryA(string text, out int a)
    {
        a = 1;
        if (text.Length == 0 || text == "+") { a = 1; return true; }
        if (text == "-") { a = -1; return true; }
        return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out a);
    }
}
