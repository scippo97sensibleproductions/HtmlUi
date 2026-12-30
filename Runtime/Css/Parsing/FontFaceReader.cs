#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads @font-face blocks into family, weight, style and sources.</summary>
internal sealed class FontFaceReader(CssScanner s, string source, DiagnosticBag bag)
{
    /// <summary>Parses the block after @font-face; returns null when unrecoverable.</summary>
    internal FontFaceRule? Read(int atLine, int atCol)
    {
        s.SkipWsAndComments();
        if (s.Eof || s.Cur != '{')
        {
            CssReports.SyntaxError(bag, source, "@font-face without a block", "add a { ... } block with font-family and src", atLine, atCol);
            s.SkipAtRuleRest();
            return null;
        }
        int openLine = s.Line, openCol = s.Col;
        s.Advance();
        var decls = new DeclarationReader(s, source, bag).ReadBlock(openLine, openCol);
        string? family = null;
        int weight = 400;
        bool italic = false;
        FontSource[]? sources = null;
        bool srcSeen = false;
        for (int i = 0; i < decls.Length; i++)
        {
            var d = decls[i];
            switch (d.Property)
            {
                case "font-family": family = ReadFamily(d); break;
                case "font-weight": weight = ParseWeight(d); break;
                case "font-style": italic = ParseStyle(d); break;
                case "src": srcSeen = true; sources = ParseSources(d); break;
                case "font-display": ParseDisplay(d); break;
                default: CssReports.UnsupportedProperty(bag, source, d.Property, "@font-face has font-family, font-weight, font-style and src", d.Line, d.Column); break;
            }
        }
        if (string.IsNullOrWhiteSpace(family))
        {
            CssReports.SyntaxError(bag, source, "@font-face without a family", "add font-family to the @font-face block", atLine, atCol);
            return null;
        }
        if (!srcSeen || sources == null || sources.Length == 0)
        {
            CssReports.SyntaxError(bag, source, "@font-face without a src", "add src with url(...) or local(...)", atLine, atCol);
            return null;
        }
        return new FontFaceRule { Family = family, Weight = weight, Italic = italic, Sources = sources, BasePath = source };
    }

    /// <summary>The family name: a quoted string verbatim, or one bare identifier. Extra names are reported, not dropped.</summary>
    private string ReadFamily(Declaration d)
    {
        var sc = new CssScanner(d.Value, d.Line, d.Column);
        sc.SkipWsAndComments();
        string family = sc.Cur is '"' or '\'' ? sc.ReadStringValue() : sc.ReadIdent();
        sc.SkipWsAndComments();
        if (!sc.Eof)
        {
            CssReports.SyntaxError(bag, source, $"extra font family in \"{d.Value.Trim()}\"", "write one family per @font-face", d.Line, d.Column);
        }
        return family;
    }

    /// <summary>Font style: normal, italic or oblique; anything else is reported and read as normal.</summary>
    private bool ParseStyle(Declaration d)
    {
        string v = d.Value.Trim();
        if (v.Equals("italic", StringComparison.OrdinalIgnoreCase) || v.Equals("oblique", StringComparison.OrdinalIgnoreCase)) return true;
        if (v.Equals("normal", StringComparison.OrdinalIgnoreCase)) return false;
        CssReports.SyntaxError(bag, source, $"invalid font-style \"{v}\"", "use normal, italic or oblique", d.Line, d.Column);
        return false;
    }

    /// <summary>Font display is accepted when valid (with CSS014, since fonts load before display here); unknown values are reported.</summary>
    private void ParseDisplay(Declaration d)
    {
        string v = d.Value.Trim();
        if (v.Equals("auto", StringComparison.OrdinalIgnoreCase)
            || v.Equals("block", StringComparison.OrdinalIgnoreCase)
            || v.Equals("swap", StringComparison.OrdinalIgnoreCase)
            || v.Equals("fallback", StringComparison.OrdinalIgnoreCase)
            || v.Equals("optional", StringComparison.OrdinalIgnoreCase))
        {
            CssReports.PartlySupported(bag, source, "font-display", v, "fonts are ready before the page is shown, so this has no effect", d.Line, d.Column);
            return;
        }
        CssReports.SyntaxError(bag, source, $"invalid font-display \"{v}\"", "use auto, block, swap, fallback or optional", d.Line, d.Column);
    }

    /// <summary>Skips a function argument list to its matching ')' (commas allowed, e.g. tech(color-COLRv0, variations)).</summary>
    private static string SkipFunctionArgs(CssScanner sc)
    {
        int depth = 1;
        while (!sc.Eof && depth > 0)
        {
            char c = sc.Cur;
            if (c == '(') depth++;
            else if (c == ')') depth--;
            if (depth == 0) break;
            sc.Advance();
        }
        if (!sc.Eof && sc.Cur == ')') sc.Advance();
        return "";
    }

    /// <summary>The weight (default 400); a range like "100 900" is refused — one @font-face per weight.</summary>
    private int ParseWeight(Declaration d)
    {
        if (FontWeightParser.TryParse(d.Value, out int weight)) return weight;
        if (d.Value.Trim().Contains(' ', System.StringComparison.Ordinal))
        {
            CssReports.SyntaxError(bag, source, $"invalid font-weight \"{d.Value.Trim()}\"", "write one @font-face per weight", d.Line, d.Column);
            return 400;
        }
        CssReports.SyntaxError(bag, source, $"invalid font-weight \"{d.Value.Trim()}\"", "use a number, normal or bold", d.Line, d.Column);
        return 400;
    }

    /// <summary>Parses the src list: url(...) and local(...) become sources, format()/tech() are accepted and ignored.</summary>
    private FontSource[] ParseSources(Declaration d)
    {
        var list = new List<FontSource>();
        var sc = new CssScanner(d.Value, d.Line, d.Column);
        while (true)
        {
            sc.SkipWsAndComments();
            if (sc.Eof) break;
            if (sc.Cur == ',') { sc.Advance(); continue; }
            int start = sc.Pos;
            string fn = sc.ReadIdent();
            if (fn.Equals("url", System.StringComparison.OrdinalIgnoreCase))
            {
                if (UrlFunction.ReadAt(d.Value, start) is not { } url)
                {
                    CssReports.SyntaxError(bag, source, "the address in src cannot be read", "write url(\"fonts/name.ttf\")", d.Line, d.Column);
                    break;
                }
                while (sc.Pos < url.End) sc.Advance();
                list.Add(new FontSource { Path = url.Address });
                continue;
            }
            sc.SkipWsAndComments();
            if (sc.Eof || sc.Cur != '(')
            {
                CssReports.SyntaxError(bag, source, $"unknown font source \"{fn}\"", "use url(...) or local(...)", d.Line, d.Column);
                break;
            }
            sc.Advance();
            sc.SkipWsAndComments();
            string inner = fn.Equals("local", System.StringComparison.OrdinalIgnoreCase) ? sc.ReadIdentOrString() : SkipFunctionArgs(sc);
            if (fn.Equals("local", System.StringComparison.OrdinalIgnoreCase))
            {
                sc.SkipWsAndComments();
                if (sc.Eof || sc.Cur != ')')
                {
                    CssReports.SyntaxError(bag, source, "unclosed font source", "close the url(...) or local(...)", d.Line, d.Column);
                    break;
                }
                sc.Advance();
                list.Add(new FontSource { Local = inner });
                continue;
            }
            if (fn.Equals("format", System.StringComparison.OrdinalIgnoreCase) || fn.Equals("tech", System.StringComparison.OrdinalIgnoreCase)) { /* args skipped above */ }
            else CssReports.SyntaxError(bag, source, $"unknown font source \"{fn}(...)\"", "use url(...) or local(...)", d.Line, d.Column);
        }
        return list.ToArray();
    }
}
