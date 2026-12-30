#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Compiles @media preludes to immutable query records; unknown input never matches.</summary>
internal static class MediaQueryParser
{
    /// <summary>Parses a media prelude, optionally nested under a parent condition.</summary>
    internal static MediaCondition? Parse(string prelude, string source, int line, int col, DiagnosticBag bag, MediaCondition? parent = null)
    {
        if (string.IsNullOrWhiteSpace(prelude))
        {
            CssReports.SyntaxError(bag, source, "empty @media condition", "@media needs a condition such as (min-width: 600px)", line, col);
            return null;
        }
        var s = new CssScanner(prelude, line, col);
        var queries = new List<MediaQuery>();
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof) break;
            var q = ParseQuery(s, source, bag);
            if (q is null) return null;
            queries.Add(q.Value);
            s.SkipWsAndComments();
            if (!s.Eof && s.Cur == ',') { s.Advance(); continue; }
            break;
        }
        if (queries.Count == 0)
        {
            CssReports.SyntaxError(bag, source, "empty @media condition", "@media needs a condition such as (min-width: 600px)", line, col);
            return null;
        }
        s.SkipWsAndComments();
        if (!s.Eof)
        {
            CssReports.SyntaxError(bag, source, "unexpected text after @media query", "check the @media prelude syntax", s.Line, s.Col);
            return null;
        }
        return new MediaCondition(queries.ToArray(), parent);
    }

    /// <summary>Parses one query: optional not/only, a type or feature list, joined by <c>and</c>.</summary>
    private static MediaQuery? ParseQuery(CssScanner s, string source, DiagnosticBag bag)
    {
        s.SkipWsAndComments();
        bool negate = false;
        if (MatchWord(s, "not")) negate = true;
        else MatchWord(s, "only");
        s.SkipWsAndComments();
        MediaType type = MediaType.All;
        MediaFeature[]? features;
        if (!s.Eof && s.Cur == '(')
        {
            features = ParseFeatureList(s, source, bag);
            if (features == null) return null;
        }
        else
        {
            string word = s.ReadIdent();
            if (word.Length == 0) { Error(s, source, bag, "bad @media condition"); return null; }
            type = word.Equals("screen", StringComparison.OrdinalIgnoreCase) ? MediaType.Screen
                : word.Equals("print", StringComparison.OrdinalIgnoreCase) ? MediaType.Print
                : word.Equals("all", StringComparison.OrdinalIgnoreCase) ? MediaType.All
                : MediaType.Unknown;
            features = [];
            if (MatchWord(s, "and"))
            {
                features = ParseFeatureList(s, source, bag);
                if (features == null) return null;
            }
        }
        // "not" must never turn a query with a broken feature into a match, so it is dropped entirely.
        if (negate)
        {
            for (int i = 0; i < features.Length; i++)
            {
                if (!features[i].IsValid) return new MediaQuery(MediaType.Unknown, [], false);
            }
        }
        return new MediaQuery(type, features, negate);
    }

    /// <summary>Parses <c>(feature) and (feature) …</c>; null when the list itself is unreadable.</summary>
    private static MediaFeature[]? ParseFeatureList(CssScanner s, string source, DiagnosticBag bag)
    {
        var list = new List<MediaFeature>();
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof || s.Cur != '(') { Error(s, source, bag, "bad @media feature list"); return null; }
            var f = ParseFeature(s, source, bag);
            if (f == null) return null;
            list.Add(f.Value);
            s.SkipWsAndComments();
            if (MatchWord(s, "and")) continue;
            break;
        }
        return list.ToArray();
    }

    // Reads one parenthesised feature; a bad one becomes an invalid feature so the rest of the query is still read.
    private static MediaFeature? ParseFeature(CssScanner s, string source, DiagnosticBag bag)
    {
        int openLine = s.Line, openCol = s.Col;
        s.Advance();
        s.SkipWsAndComments();
        string name = s.ReadIdent();
        s.SkipWsAndComments();
        if (!s.Eof && s.Cur is '>' or '<' or '=' or '≤' or '≥')
        {
            string rangeHint = name.Contains("height", StringComparison.OrdinalIgnoreCase) ? "write (min-height: 600px)" : "write (min-width: 600px)";
            CssReports.SyntaxError(bag, source, "range syntax in @media is not supported", rangeHint, openLine, openCol);
            SkipNested(s);
            if (!s.Eof) s.Advance();
            return MediaFeature.Broken;
        }
        string? value = null;
        if (!s.Eof && s.Cur == ':')
        {
            s.Advance();
            s.SkipWsAndComments();
            int start = s.Pos;
            SkipNested(s);
            value = s.Text[start..s.Pos].Trim();
        }
        else
        {
            SkipNested(s);
        }
        if (s.Eof || s.Cur != ')') { Error(s, source, bag, "unclosed @media feature"); return null; }
        s.Advance();
        var feature = MediaFeatureTable.Read(name, value, out string? problem, out string? featureHint);
        if (problem != null) CssReports.SyntaxError(bag, source, problem, featureHint ?? "", openLine, openCol);
        return feature;
    }

    /// <summary>Advances to the closing ')' of this feature, tracking nested parens (e.g. calc(...)).</summary>
    private static void SkipNested(CssScanner s)
    {
        int depth = 0;
        while (!s.Eof && (depth > 0 || s.Cur != ')'))
        {
            if (s.Cur == '(') depth++;
            else if (s.Cur == ')') depth--;
            s.Advance();
        }
    }

    /// <summary>Reports a prelude syntax error at the cursor.</summary>
    private static void Error(CssScanner s, string source, DiagnosticBag bag, string message)
        => CssReports.SyntaxError(bag, source, message, "check the @media prelude syntax", s.Line, s.Col);

    /// <summary>Skips whitespace/comments and consumes the word if it follows; rewinds otherwise.</summary>
    private static bool MatchWord(CssScanner s, string word)
    {
        s.SkipWsAndComments();
        var mark = s.Mark();
        string id = s.ReadIdent();
        if (string.Equals(id, word, StringComparison.OrdinalIgnoreCase)) return true;
        s.Reset(mark);
        return false;
    }
}
