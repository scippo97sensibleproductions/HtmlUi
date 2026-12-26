#nullable enable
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
        name = name.ToLowerInvariant();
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
            string m = s.ReadIdent().ToLowerInvariant();
            if (m == "i") ignoreCase = true;
            else if (m == "s") ignoreCase = false;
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
