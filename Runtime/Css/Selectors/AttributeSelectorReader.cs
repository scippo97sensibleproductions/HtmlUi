#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Reads one attribute selector inside brackets.</summary>
internal static class AttributeSelectorReader
{
    /// <summary>Parses from '[' through ']' into an attribute selector.</summary>
    internal static AttributeSelector Read(CssScanner s)
    {
        s.Advance();
        s.SkipWsAndComments();
        string name = s.ReadIdent();
        if (name.Length == 0) throw SelectorSyntaxException.At(s, "bad attribute selector", "write an attribute name inside [ ]");
        name = ToLowerAscii(name);
        s.SkipWsAndComments();
        if (!s.Eof && s.Cur == ']') { s.Advance(); return new AttributeSelector(name, AttributeOperator.Exists, "", false); }
        char op = '=';
        if (!s.Eof && s.Cur is '=' or '~' or '|' or '^' or '$' or '*')
        {
            char first = s.Advance();
            if (first == '=') op = '=';
            else
            {
                if (s.Eof || s.Cur != '=') throw SelectorSyntaxException.At(s, "bad attribute operator", "use =, ~=, |=, ^=, $= or *=");
                s.Advance();
                op = first;
            }
        }
        else throw SelectorSyntaxException.At(s, "bad attribute selector", "use =, ~=, |=, ^=, $= or *= after the name");
        s.SkipWsAndComments();
        string value = ReadValue(s);
        s.SkipWsAndComments();
        bool ignoreCase = false;
        if (!s.Eof && s.Cur != ']')
        {
            string m = s.ReadIdent();
            if (m.Equals("i", StringComparison.OrdinalIgnoreCase)) ignoreCase = true;
            else if (m.Equals("s", StringComparison.OrdinalIgnoreCase)) ignoreCase = false;
            else throw SelectorSyntaxException.At(s, "bad attribute modifier", "use i or s after the value");
            s.SkipWsAndComments();
        }
        if (s.Eof || s.Cur != ']') throw SelectorSyntaxException.At(s, "unclosed attribute selector", "close the [ ] brackets");
        s.Advance();
        var kind = op switch
        {
            '=' => AttributeOperator.Equals,
            '~' => AttributeOperator.Includes,
            '|' => AttributeOperator.Dash,
            '^' => AttributeOperator.Prefix,
            '$' => AttributeOperator.Suffix,
            _ => AttributeOperator.Contains,
        };
        return new AttributeSelector(name, kind, value, ignoreCase);
    }

    // Attribute names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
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

    /// <summary>Reads the comparison value: a quoted string or one bare identifier.</summary>
    private static string ReadValue(CssScanner s)
    {
        if (!s.Eof && (s.Cur == '"' || s.Cur == '\''))
        {
            return s.ReadStringValue();
        }
        string ident = s.ReadIdent();
        if (ident.Length > 0) return ident;
        throw SelectorSyntaxException.At(s, "bad attribute value", "put the value in quotes");
    }
}
