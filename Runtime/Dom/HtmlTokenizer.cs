#nullable enable

using System.Text;

namespace HtmlUi.Dom;

/// <summary>
/// Scanner with explicit states for text, tags, attributes, comments, doctype and raw text.
/// It never throws on page input; anything odd simply produces the closest token.
/// </summary>
internal sealed class HtmlTokenizer
{
    private readonly string input;
    private int pos;
    private int line = 1;
    private int column = 1;

    internal HtmlTokenizer(string input) { this.input = input ?? ""; }

    /// <summary>True at end of input.</summary>
    private bool Eof => pos >= input.Length;

    /// <summary>Current character, or NUL at end of input.</summary>
    private char Peek() { return Eof ? '\0' : input[pos]; }

    /// <summary>Character <paramref name="offset"/> ahead, or NUL past the end.</summary>
    private char PeekAt(int offset) { int i = pos + offset; return i >= input.Length ? '\0' : input[i]; }

    /// <summary>Consumes one character and advances the 1-based line/column counters.</summary>
    private char Advance()
    {
        if (Eof) return '\0';
        char c = input[pos++];
        if (c == '\n') { line++; column = 1; }
        else column++;
        return c;
    }

    /// <summary>Consumes <paramref name="count"/> characters, keeping line/column exact.</summary>
    private void AdvanceBy(int count) { for (int i = 0; i < count; i++) Advance(); }

    /// <summary>Reads the next token, or null at end of input.</summary>
    internal HtmlToken? Next()
    {
        if (Eof) return null;
        int startLine = line, startCol = column;
        if (Peek() == '<')
        {
            if (PeekAt(1) == '!' && PeekAt(2) == '-' && PeekAt(3) == '-')
                return ReadComment(startLine, startCol);
            if (PeekAt(1) == '!')
                return ReadDoctype(startLine, startCol);
            if (PeekAt(1) == '/')
                return ReadEndTag(startLine, startCol);
            if (IsAsciiLetter(PeekAt(1)))
                return ReadStartTag(startLine, startCol);
            // A '<' that opens nothing is literal text.
            var sb = new StringBuilder();
            sb.Append(Advance());
            ReadTextRun(sb);
            return MakeText(sb.ToString(), startLine, startCol);
        }
        var text = new StringBuilder();
        ReadTextRun(text);
        return MakeText(text.ToString(), startLine, startCol);
    }

    /// <summary>Builds a text token with entities decoded (&amp;amp; → &amp;); the position is where the run started.</summary>
    private static HtmlToken MakeText(string raw, int lineNo, int colNo)
    {
        return new HtmlToken { Kind = HtmlTokenKind.Text, Text = HtmlEntities.Decode(raw), Line = lineNo, Column = colNo };
    }

    /// <summary>Reads text until the next real tag opener; a stray '&lt;' that opens nothing stays literal text.</summary>
    private void ReadTextRun(StringBuilder sb)
    {
        while (!Eof)
        {
            char c = Peek();
            if (c == '<')
            {
                char n = PeekAt(1);
                if (IsAsciiLetter(n) || n == '/' || n == '!')
                    break;
            }
            sb.Append(Advance());
        }
    }

    /// <summary>Reads a comment through its closing marker; an unclosed comment swallows the rest and is flagged cut off.</summary>
    private HtmlToken ReadComment(int startLine, int startCol)
    {
        AdvanceBy(4);
        var sb = new StringBuilder();
        bool isClosed = false;
        while (!Eof)
        {
            if (Peek() == '-' && PeekAt(1) == '-' && PeekAt(2) == '>')
            {
                AdvanceBy(3);
                isClosed = true;
                break;
            }
            sb.Append(Advance());
        }
        return new HtmlToken { Kind = HtmlTokenKind.Comment, Text = sb.ToString(), Line = startLine, Column = startCol, IsCutOff = !isClosed };
    }

    /// <summary>Reads a doctype (or any other <c>&lt;!…&gt;</c>) up to <c>&gt;</c>; the tree builder ignores it.</summary>
    private HtmlToken ReadDoctype(int startLine, int startCol)
    {
        AdvanceBy(2);
        var sb = new StringBuilder();
        while (!Eof && Peek() != '>') sb.Append(Advance());
        if (!Eof) Advance();
        return new HtmlToken { Kind = HtmlTokenKind.Doctype, Text = sb.ToString(), Line = startLine, Column = startCol };
    }

    /// <summary>Reads an end tag name and skips anything up to <c>&gt;</c>, as browsers forgive junk there.</summary>
    private HtmlToken ReadEndTag(int startLine, int startCol)
    {
        AdvanceBy(2);
        var name = ReadTagName();
        while (!Eof && Peek() != '>') Advance();
        bool cutOff = Eof;
        if (!Eof) Advance();
        return new HtmlToken { Kind = HtmlTokenKind.EndTag, Tag = HtmlTags.ToLowerAscii(name), Line = startLine, Column = startCol, IsCutOff = cutOff };
    }

    /// <summary>Reads a start tag with its attributes; a trailing <c>/&gt;</c> sets SelfClosing and end-of-input marks it cut off.</summary>
    private HtmlToken ReadStartTag(int startLine, int startCol)
    {
        Advance();
        string name = HtmlTags.ToLowerAscii(ReadTagName());
        var token = new HtmlToken { Kind = HtmlTokenKind.StartTag, Tag = name, Line = startLine, Column = startCol };
        while (true)
        {
            SkipWhitespace();
            if (Eof) { token.IsCutOff = true; break; }
            char c = Peek();
            if (c == '>') { Advance(); break; }
            if (c == '/')
            {
                Advance();
                SkipWhitespace();
                if (!Eof && Peek() == '>') { Advance(); token.SelfClosing = true; break; }
                continue;
            }
            ReadAttribute(token);
        }
        return token;
    }

    /// <summary>Reads a tag name up to whitespace, <c>/</c>, <c>&gt;</c> or <c>&lt;</c>.</summary>
    private string ReadTagName()
    {
        var sb = new StringBuilder();
        while (!Eof)
        {
            char c = Peek();
            if (char.IsWhiteSpace(c) || c == '/' || c == '>' || c == '<') break;
            sb.Append(Advance());
        }
        return sb.ToString();
    }

    /// <summary>Reads one attribute (name lower-cased, entities decoded); a bare name gets an empty value.</summary>
    private void ReadAttribute(HtmlToken token)
    {
        var nameSb = new StringBuilder();
        while (!Eof)
        {
            char c = Peek();
            if (char.IsWhiteSpace(c) || c == '=' || c == '/' || c == '>' || c == '<') break;
            nameSb.Append(Advance());
        }
        if (nameSb.Length == 0)
        {
            if (!Eof) Advance();
            return;
        }
        string attrName = HtmlTags.ToLowerAscii(nameSb.ToString());
        SkipWhitespace();
        string value = "";
        if (!Eof && Peek() == '=')
        {
            Advance();
            SkipWhitespace();
            value = ReadAttributeValue();
        }
        token.Attributes.Add(new(attrName, HtmlEntities.Decode(value)));
    }

    /// <summary>Reads a quoted or unquoted attribute value; an unclosed quote runs to end of input.</summary>
    private string ReadAttributeValue()
    {
        if (Eof) return "";
        char c = Peek();
        if (c == '"' || c == '\'')
        {
            char quote = Advance();
            var sb = new StringBuilder();
            while (!Eof && Peek() != quote) sb.Append(Advance());
            if (!Eof) Advance();
            return sb.ToString();
        }
        if (c == '>') return "";
        var unquoted = new StringBuilder();
        while (!Eof)
        {
            char ch = Peek();
            if (char.IsWhiteSpace(ch) || ch == '>') break;
            unquoted.Append(Advance());
        }
        return unquoted.ToString();
    }

    /// <summary>Reads raw text up to and including the matching end tag (style/script), without entity decoding.</summary>
    internal string ReadRawText(string tag, out int rawLine, out int rawColumn, out bool closed)
    {
        rawLine = line;
        rawColumn = column;
        closed = false;
        var sb = new StringBuilder();
        string closer = "</" + tag;
        while (!Eof)
        {
            if (Peek() == '<' && MatchesAt(closer))
            {
                int end = pos + closer.Length;
                if (end >= input.Length || input[end] == '>' || input[end] == '/' || char.IsWhiteSpace(input[end]))
                {
                    AdvanceBy(closer.Length);
                    while (!Eof && Peek() != '>') Advance();
                    if (!Eof) Advance();
                    closed = true;
                    break;
                }
            }
            sb.Append(Advance());
        }
        return sb.ToString();
    }

    /// <summary>Case-insensitive prefix test at the current position, for finding a raw-text closer.</summary>
    private bool MatchesAt(string prefix)
    {
        if (pos + prefix.Length > input.Length) return false;
        for (int i = 0; i < prefix.Length; i++)
            if (char.ToLowerInvariant(input[pos + i]) != prefix[i]) return false;
        return true;
    }

    /// <summary>Skips whitespace between tag parts.</summary>
    private void SkipWhitespace()
    {
        while (!Eof && char.IsWhiteSpace(Peek())) Advance();
    }

    /// <summary>True for A–Z / a–z; only these may follow <c>&lt;</c> to open a tag.</summary>
    private static bool IsAsciiLetter(char c)
    {
        return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
    }
}
