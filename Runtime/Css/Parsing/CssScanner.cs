#nullable enable
using System;
using System.Text;

namespace HtmlUi.Css;

/// <summary>Character cursor with line/column tracking shared by the CSS parsers, so diagnostics point at real places.</summary>
internal sealed class CssScanner
{
    private readonly string text;
    /// <summary>Offset of the cursor in the source text.</summary>
    internal int Pos { get; private set; }

    /// <summary>1-based line at the cursor.</summary>
    internal int Line { get; private set; }

    /// <summary>1-based column at the cursor.</summary>
    internal int Col { get; private set; }

    /// <summary>A scanner over <paramref name="text"/>, starting at the given 1-based line/column (for embedded styles).</summary>
    internal CssScanner(string text, int firstLine, int firstCol = 1)
    {
        this.text = text ?? "";
        Line = firstLine <= 0 ? 1 : firstLine;
        Col = firstCol <= 0 ? 1 : firstCol;
    }

    /// <summary>True at end of text.</summary>
    internal bool Eof => Pos >= text.Length;

    /// <summary>Character at the cursor, or NUL at the end.</summary>
    internal char Cur => Eof ? '\0' : text[Pos];

    /// <summary>Character <paramref name="ahead"/> positions past the cursor, or NUL past the end.</summary>
    internal char Peek(int ahead) => Pos + ahead < text.Length ? text[Pos + ahead] : '\0';

    /// <summary>The full source text.</summary>
    internal string Text => text;

    /// <summary>Saves the current position for a later Reset.</summary>
    internal ScannerMark Mark() => new(Pos, Line, Col);

    /// <summary>Restores a saved position.</summary>
    internal void Reset(ScannerMark mark) { Pos = mark.Pos; Line = mark.Line; Col = mark.Col; }

    /// <summary>Consumes one character, keeping line/column exact.</summary>
    internal char Advance()
    {
        if (Eof) return '\0';
        char c = text[Pos++];
        if (c == '\n') { Line++; Col = 1; }
        else Col++;
        return c;
    }

    /// <summary>True when a CSS comment starts at the cursor.</summary>
    internal bool IsCommentStart() => StyleTextReader.IsCommentStart(text, Pos);

    /// <summary>Advances to an absolute offset (the end of a string or comment found by StyleTextReader).</summary>
    private void AdvanceTo(int end)
    {
        while (Pos < end) Advance();
    }

    /// <summary>Skips whitespace and comments, returning true when anything was consumed.</summary>
    internal bool SkipWsAndComments()
    {
        bool any = false;
        while (!Eof)
        {
            char c = Cur;
            if (c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '\f') { Advance(); any = true; continue; }
            if (IsCommentStart()) { ConsumeComment(); any = true; continue; }
            break;
        }
        return any;
    }

    /// <summary>Consumes a comment without building a string; the raw range stays available via Pos.</summary>
    internal void ConsumeComment()
    {
        ScannerMark start = Mark();
        AdvanceTo(StyleTextReader.AfterComment(text, Pos));
        if (Pos - start.Pos < 4 || text[Pos - 2] != '*' || text[Pos - 1] != '/') OpenComment = start;
    }

    /// <summary>Where a comment starts that never ends; null when all of them do.</summary>
    internal ScannerMark? OpenComment { get; private set; }

    /// <summary>Consumes a quoted string and returns its raw range; content stays in the source text.</summary>
    internal (int Start, int End, bool Closed) ConsumeStringRange()
    {
        int start = Pos;
        AdvanceTo(StyleTextReader.AfterString(text, start, out bool closed));
        return (start, Pos, closed);
    }

    /// <summary>Reads a quoted string's value with escapes decoded once, through the scanner.</summary>
    internal string ReadStringValue()
    {
        var (start, end, _) = ConsumeStringRange();
        string raw = text[start..end];
        string inner = raw.Length >= 2 && raw[raw.Length - 1] == raw[0] ? raw[1..^1] : raw.Length > 1 ? raw[1..] : "";
        return DecodeEscapes(inner);
    }

    /// <summary>
    /// Consumes until a stop character outside strings, comments and brackets, or to the end.
    /// Returns the raw range [start, Pos) and the stop character found; it is not consumed.
    /// </summary>
    internal ScanRange ConsumeUntil(string stops)
    {
        int start = Pos;
        int paren = 0, bracket = 0, brace = 0;
        ScannerMark openParen = default, openBracket = default;
        ScannerMark? openString = null;
        while (!Eof)
        {
            char c = Cur;
            if (c is '"' or '\'')
            {
                var place = Mark();
                if (!ConsumeStringRange().Closed) openString ??= place;
                continue;
            }
            if (IsCommentStart()) { ConsumeComment(); continue; }
            if (paren + bracket + brace == 0 && stops.Contains(c, StringComparison.Ordinal)) return new(start, Pos, c, default, openString);
            if (c == '\\') Advance();
            else if (c == '(') { if (paren++ == 0) openParen = Mark(); }
            else if (c == ')') paren = Math.Max(0, paren - 1);
            else if (c == '[') { if (bracket++ == 0) openBracket = Mark(); }
            else if (c == ']') bracket = Math.Max(0, bracket - 1);
            else if (c == '{') brace++;
            else if (c == '}') brace = Math.Max(0, brace - 1);
            Advance();
        }
        if (paren > 0) return new(start, Pos, '(', openParen, openString);
        if (bracket > 0) return new(start, Pos, '[', openBracket, openString);
        return new(start, Pos, '\0', default, openString);
    }

    /// <summary>Consumes a balanced block starting at the current '{' through its matching '}'.</summary>
    internal void SkipBlock()
    {
        int depth = 0;
        while (!Eof)
        {
            char c = Cur;
            if (c == '"' || c == '\'') { ConsumeStringRange(); continue; }
            if (IsCommentStart()) { ConsumeComment(); continue; }
            if (c == '\\') { Advance(); if (!Eof) Advance(); continue; }
            if (c == '{') depth++;
            else if (c == '}')
            {
                depth--;
                Advance();
                if (depth <= 0) return;
                continue;
            }
            Advance();
        }
    }

    /// <summary>Skips the rest of an at-rule: to its ';', or through its balanced block.</summary>
    internal void SkipAtRuleRest()
    {
        var r = ConsumeUntil(";{");
        if (r.Stop == ';') Advance();
        else if (r.Stop == '{') SkipBlock();
    }

    /// <summary>Reports whether the cursor starts an identifier (letter, _, -, >127, or escape).</summary>
    internal bool AtIdentStart()
    {
        if (Eof) return false;
        char c = Cur;
        if (c == '\\') return true;
        if (char.IsLetter(c) || c == '_' || c >= 128) return true;
        if (c == '-') return Peek(1) is var n && (char.IsLetter(n) || n is '_' or '-' || n >= 128 || n == '\\');
        return false;
    }

    /// <summary>Reads an identifier; returns "" when the text does not start like one.</summary>
    internal string ReadIdent()
    {
        if (!AtIdentStart()) return "";
        var sb = new StringBuilder();
        while (!Eof)
        {
            char c = Cur;
            if (c == '\\') { ReadEscape(sb); continue; }
            if (ValueTokenizer.IsIdentChar(c)) { sb.Append(Advance()); continue; }
            break;
        }
        return sb.ToString();
    }

    /// <summary>Reads one backslash escape at the cursor and appends the decoded text.</summary>
    internal void ReadEscape(StringBuilder sb)
    {
        Advance();
        if (Eof) { sb.Append('\uFFFD'); return; }
        if (char.IsAsciiHexDigit(Cur))
        {
            int hex = 0, count = 0;
            while (!Eof && count < 6 && char.IsAsciiHexDigit(Cur)) { hex = hex * 16 + HexValue(Advance()); count++; }
            if (!Eof && Cur == '\r')
            {
                Advance();
                if (!Eof && Cur == '\n') Advance();
            }
            else if (!Eof && Cur is ' ' or '\t' or '\n' or '\f') Advance();
            AppendCodePoint(sb, hex);
        }
        else if (Cur == '\r')
        {
            Advance();
            if (!Eof && Cur == '\n') Advance();
        }
        else if (Cur is '\n' or '\f') Advance();
        else sb.Append(Advance());
    }

    /// <summary>Appends a code point, using U+FFFD for zero, surrogates and values above U+10FFFF.</summary>
    internal static void AppendCodePoint(StringBuilder sb, int codePoint)
    {
        if (codePoint <= 0 || codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))
        {
            sb.Append('\uFFFD');
            return;
        }
        if (codePoint <= 0xFFFF) sb.Append((char)codePoint);
        else sb.Append(char.ConvertFromUtf32(codePoint));
    }

    /// <summary>Reads an identifier or a quoted string and returns the inner text without quotes.</summary>
    internal string ReadIdentOrString()
    {
        if (!Eof && (Cur == '"' || Cur == '\'')) return ReadStringValue();
        return ReadIdent();
    }

    /// <summary>Value of one ASCII hex digit.</summary>
    private static int HexValue(char digit) => char.IsAsciiDigit(digit) ? digit - '0' : (digit | 0x20) - 'a' + 10;

    /// <summary>Decodes backslash escapes in string content; the one escape implementation.</summary>
    internal static string DecodeEscapes(string s)
    {
        if (s.IndexOf('\\', StringComparison.Ordinal) < 0) return s;
        var scanner = new CssScanner(s, 1);
        var sb = new StringBuilder(s.Length);
        while (!scanner.Eof)
        {
            if (scanner.Cur == '\\') scanner.ReadEscape(sb);
            else sb.Append(scanner.Advance());
        }
        return sb.ToString();
    }
}
