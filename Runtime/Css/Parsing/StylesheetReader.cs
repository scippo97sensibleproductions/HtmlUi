#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Owns rule lists, at-rule dispatch and source order for one stylesheet parse.</summary>
internal sealed class StylesheetReader(CssScanner s, string source, DiagnosticBag bag)
{
    private const int MaxDepth = 32;

    // At-rule names are ASCII keywords; fold A-Z by hand so no locale enters the dispatch name (CA1308).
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

    /// <summary>Style rules in source order.</summary>
    private readonly List<StyleRule> rules = [];

    /// <summary>@keyframes by name; a later rule of the same name replaces the earlier.</summary>
    private readonly Dictionary<string, KeyframesRule> keyframes = new(StringComparer.Ordinal);

    /// <summary>@font-face rules in source order.</summary>
    private readonly List<FontFaceRule> fonts = [];
    private int order;

    /// <summary>Runs the whole stylesheet and returns the collected pieces.</summary>
    internal Stylesheet Read()
    {
        ReadRuleList(null, 0, null);
        return new Stylesheet { Rules = rules.ToArray(), Keyframes = keyframes, FontFaces = fonts.ToArray() };
    }

    /// <summary>Reads rules until the closing brace (or end of text at top level), carrying the enclosing @media condition.</summary>
    private void ReadRuleList(MediaCondition? media, int depth, ScannerMark? openBrace)
    {
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof)
            {
                if (openBrace is { } open) CssReports.SyntaxError(bag, source, "Missing }", "close the @media block with }", open.Line, open.Col);
                return;
            }
            if (s.Cur == '}')
            {
                if (openBrace == null)
                {
                    CssReports.SyntaxError(bag, source, "unexpected }", "remove the stray closing brace", s.Line, s.Col);
                    s.Advance();
                    continue;
                }
                s.Advance();
                return;
            }
            if (s.Cur == '@') { ReadAtRule(media, depth); continue; }
            ReadStyleRule(media);
        }
    }

    /// <summary>Reads one selector + block and appends the rule; a bad selector drops only this rule.</summary>
    private void ReadStyleRule(MediaCondition? media)
    {
        int startLine = s.Line, startCol = s.Col;
        var range = s.ConsumeUntil("{;}");
        string selectorText = s.Text[range.Start..range.End];
        if (range.Stop != '{')
        {
            CssReports.SyntaxError(bag, source, "missing block", "add a { ... } block after the selector", startLine, startCol);
            // Browsers read "div; p { ... }" as one broken rule, so its block goes too.
            if (range.Stop == ';' && s.ConsumeUntil("{}").Stop == '{') s.SkipBlock();
            else s.Advance();
            return;
        }
        int openLine = s.Line, openCol = s.Col;
        s.Advance();
        var decls = new DeclarationReader(s, source, bag).ReadBlock(openLine, openCol);
        if (selectorText.Trim().Length == 0)
        {
            CssReports.BadSelector(bag, source, "empty selector", "write a selector such as div, .class or #id", startLine, startCol);
            return;
        }
        var list = SelectorParser.ParseAt(selectorText, source, startLine, startCol, bag);
        if (list == null || list.Items.Count == 0) return;
        rules.Add(new StyleRule { Selectors = list, Declarations = decls, Media = media, Order = order++ });
    }

    /// <summary>Dispatches an at-rule by name; unsupported and unknown ones are reported and skipped.</summary>
    private void ReadAtRule(MediaCondition? media, int depth)
    {
        int atLine = s.Line, atCol = s.Col;
        s.Advance();
        string name = ToLowerAscii(s.ReadIdent());
        if (name.Length == 0)
        {
            CssReports.SyntaxError(bag, source, "bad at-rule", "write an at-rule name after @", atLine, atCol);
            s.SkipAtRuleRest();
            return;
        }
        switch (name)
        {
            case "charset": ReadCharset(atLine, atCol); break;
            case "import":
                CssReports.UnsupportedAt(bag, source, "import", "use another <link>", atLine, atCol);
                s.SkipAtRuleRest();
                break;
            case "media": ReadMedia(atLine, atCol, media, depth); break;
            case "keyframes":
                var kf = new KeyframesReader(s, source, bag).Read();
                if (kf != null) keyframes[kf.Name] = kf;
                break;
            case "font-face":
                var ff = new FontFaceReader(s, source, bag).Read(atLine, atCol);
                if (ff != null) fonts.Add(ff);
                break;
            case "supports": case "layer": case "container": case "property":
                CssReports.UnsupportedAt(bag, source, name, "write plain rules instead", atLine, atCol);
                s.SkipAtRuleRest();
                break;
            default:
                CssReports.UnknownAt(bag, source, name, atLine, atCol);
                s.SkipAtRuleRest();
                break;
        }
    }

    /// <summary>@charset is accepted and ignored (input is already text); a block form is an error.</summary>
    private void ReadCharset(int atLine, int atCol)
    {
        var r = s.ConsumeUntil(";{");
        if (r.Stop == ';') { s.Advance(); return; }
        if (r.Stop == '{')
        {
            CssReports.SyntaxError(bag, source, "@charset with a block", "end @charset with ; instead", s.Line, s.Col);
            s.SkipBlock();
        }
    }

    /// <summary>Reads an @media block recursively; nesting past the depth cap is reported and skipped.</summary>
    private void ReadMedia(int atLine, int atCol, MediaCondition? parent, int depth)
    {
        var range = s.ConsumeUntil("{;}");
        string prelude = s.Text[range.Start..range.End];
        if (range.Stop != '{')
        {
            CssReports.SyntaxError(bag, source, "@media without a block", "add a { ... } block after the condition", atLine, atCol);
            if (range.Stop == ';') s.Advance();
            return;
        }
        if (depth >= MaxDepth)
        {
            CssReports.SyntaxError(bag, source, "@media nested too deep", "flatten the @media rules", atLine, atCol);
            s.SkipBlock();
            return;
        }
        // A condition without queries never matches: the rules of a broken @media are read but not applied.
        var condition = MediaQueryParser.Parse(prelude, source, atLine, atCol, bag, parent) ?? new MediaCondition([], parent);
        var openBrace = s.Mark();
        s.Advance();
        ReadRuleList(condition, depth + 1, openBrace);
    }
}
