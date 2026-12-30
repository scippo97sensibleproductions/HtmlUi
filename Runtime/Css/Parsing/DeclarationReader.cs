#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads one declaration block, recovering from the usual author mistakes with diagnostics.</summary>
internal sealed class DeclarationReader(CssScanner s, string source, DiagnosticBag bag)
{
    /// <summary>Property name and its place, plus whether it is a custom property.</summary>
    private readonly struct Head(string name, bool custom, int line, int col)
    {
        /// <summary>Property name (lower-cased unless custom, whose case matters).</summary>
        public string Name { get; } = name;

        /// <summary>True for <c>--name</c> custom properties.</summary>
        public bool Custom { get; } = custom;

        /// <summary>1-based line of the name.</summary>
        public int Line { get; } = line;

        /// <summary>1-based column of the name.</summary>
        public int Col { get; } = col;
    }

    /// <summary>Raw value text with its scan range; Dropped when the missing-';' recovery gave up on it.</summary>
    private readonly struct RawValue(string text, ScanRange range, bool dropped)
    {
        /// <summary>Value text as read (comments still inside).</summary>
        public string Text { get; } = text;

        /// <summary>Where the value started and stopped in the source.</summary>
        public ScanRange Range { get; } = range;

        /// <summary>True when recovery dropped this declaration entirely.</summary>
        public bool Dropped { get; } = dropped;
    }

    // Property names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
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

    /// <summary>Reads declarations until the matching '}'. A style attribute has no braces and ends with its text.</summary>
    internal Declaration[] ReadBlock(int openLine, int openCol, bool endsWithText = false)
    {
        var decls = new List<Declaration>();
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof)
            {
                if (!endsWithText) CssReports.SyntaxError(bag, source, "Missing }", "close the block with }", openLine, openCol);
                return decls.ToArray();
            }
            if (s.Cur == '}') { s.Advance(); return decls.ToArray(); }
            if (s.Cur == ';') { s.Advance(); continue; }
            if (s.Cur == '{') { SkipNestedRule(); continue; }
            var mark = s.Mark();
            var range = s.ConsumeUntil("{;}");
            if (range.Stop == '{')
            {
                s.Reset(mark);
                SkipNestedRule();
                continue;
            }
            s.Reset(mark);
            var d = ReadDeclaration();
            if (d != null) decls.Add(d);
        }
    }

    /// <summary>Reports a nested rule and skips to the end of its block, however it was written.</summary>
    private void SkipNestedRule()
    {
        CssReports.SyntaxError(bag, source, "Rules cannot be nested", "write it as its own rule", s.Line, s.Col);
        var r = s.ConsumeUntil("{;}");
        if (r.Stop == '{') s.SkipBlock();
        else if (r.Stop == ';') s.Advance();
    }

    /// <summary>Reads one declaration; null when it was dropped, with the scanner left past it.</summary>
    private Declaration? ReadDeclaration()
    {
        if (!TryReadHead(out var head)) return null;
        var raw = ReadRawValue(head);
        return raw.Dropped ? null : FinishValue(head, raw);
    }

    /// <summary>Reads "name :" up front; a bad head is reported here and the declaration skipped.</summary>
    private bool TryReadHead(out Head head)
    {
        int line = s.Line, col = s.Col;
        string name = s.ReadIdent();
        if (name.Length == 0 || !SkipToColon())
        {
            head = default;
            CssReports.SyntaxError(bag, source, "bad declaration", "write a property name followed by :", line, col);
            SkipEndOfDeclaration();
            return false;
        }
        bool custom = name.StartsWith("--", StringComparison.Ordinal);
        head = new Head(custom ? name : ToLowerAscii(name), custom, line, col);
        return true;
    }

    /// <summary>Skips whitespace and comments, then consumes the ':' after a property name.</summary>
    private bool SkipToColon()
    {
        s.SkipWsAndComments();
        if (s.Eof || s.Cur != ':') return false;
        s.Advance();
        return true;
    }

    /// <summary>
    /// Reads the raw value to ';' or '}'. A top-level ':' inside it means a ';' was forgotten:
    /// the value then ends at the last line break before that colon and reading resumes right
    /// after it, or the declaration is dropped when the colon shares the value's line.
    /// </summary>
    private RawValue ReadRawValue(Head head)
    {
        var start = s.Mark();
        var range = s.ConsumeUntil(";}");
        // An unclosed '(' consumed to EOF would eat the rest of the stylesheet; recover at the
        // last ';' or '}' inside the range so following rules survive (FinishValue reports it).
        if (range.Stop is '(' or '[')
        {
            int at = LastRecoveryPoint(s.Text.AsSpan(range.Start, range.End - range.Start));
            if (at > 0)
            {
                s.Reset(start);
                while (s.Pos < range.Start + at && !s.Eof) s.Advance();
                range = new ScanRange(range.Start, range.Start + at, ';', range.Unclosed, range.OpenString);
            }
        }
        string raw = s.Text[range.Start..range.End];
        if (head.Custom) { EndValue(range); return new RawValue(raw, range, false); }
        int colon = DeclarationValue.FirstTopLevelColon(raw);
        if (colon < 0) { EndValue(range); return new RawValue(raw, range, false); }
        CssReports.SyntaxError(bag, source, $"Missing ; after \"{head.Name}\"", "add a ; between declarations", head.Line, head.Col);
        int cut = DeclarationValue.LastLineBreakBefore(raw, colon);
        if (cut < 0) { EndValue(range); return new RawValue(raw, range, true); }
        s.Reset(start);
        int target = range.Start + cut + 1;
        while (s.Pos < target && !s.Eof) s.Advance();
        return new RawValue(raw[..cut], range, false);
    }

    /// <summary>Finishes a raw value; an open string drops it, an unclosed bracket is only reported.</summary>
    private Declaration? FinishValue(Head head, RawValue raw)
    {
        int end = raw.Range.Start + raw.Text.Length;
        if (raw.Range.OpenString is { } open && open.Pos < end)
        {
            CssReports.SyntaxError(bag, source, "unterminated string", "close the string with the same quote", open.Line, open.Col);
            return null;
        }
        if (raw.Range.Stop is '(' or '[' && raw.Range.Unclosed.Pos < end)
        {
            char bracket = raw.Range.Stop;
            var place = raw.Range.Unclosed;
            CssReports.SyntaxError(bag, source, bracket == '(' ? "Missing )" : "Missing ]", bracket == '(' ? "close the ( with )" : "close the [ with ]", place.Line, place.Col);
        }
        string value = DeclarationValue.ExtractImportant(DeclarationValue.StripComments(raw.Text).Trim(), out bool important);
        if (value.Length == 0)
        {
            CssReports.SyntaxError(bag, source, "missing value", "write a value after the :", head.Line, head.Col);
            return null;
        }
        return new Declaration { Property = head.Name, Value = value, Important = important, Source = source, Line = head.Line, Column = head.Col };
    }

    /// <summary>Index just past the last top-level ';' or '}' in <paramref name="text"/>, or -1 (strings/comments skipped).</summary>
    private static int LastRecoveryPoint(ReadOnlySpan<char> text)
    {
        int last = -1;
        var scan = new StyleTextReader(text);
        while (scan.MoveNext())
        {
            if (scan.IsComment) continue;
            char c = scan.Current;
            if (scan.Depth == 0 && c is ';' or '}') last = scan.End;
        }
        return last;
    }

    /// <summary>Steps over the ';' that ended a value, when one was found.</summary>
    private void EndValue(ScanRange range)
    {
        if (range.Stop == ';') s.Advance();
    }

    /// <summary>Skips a broken declaration to its ';' (consuming it), so the next one can be read.</summary>
    private void SkipEndOfDeclaration()
    {
        var r = s.ConsumeUntil(";}");
        if (r.Stop == ';') s.Advance();
    }
}
