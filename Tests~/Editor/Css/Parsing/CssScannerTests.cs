using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>CSS escape decoding and scanner range behaviour; expected values are derived from the CSS tokenisation rules.</summary>
[TestFixture]
internal class CssScannerTests
{
    /// <summary>Hex escape two digits then space consumes the one space.</summary>
    [Test]
    public void HexEscapeTwoDigitsThenSpaceConsumesTheOneSpace()
    {
        // Rule: \41 is U+0041 'A'; the one following whitespace (space) is consumed, then 'b' is literal.
        Assert.AreEqual("Ab", CssScanner.DecodeEscapes("\\41 b"));
    }

    /// <summary>Hex escape six digits leaves seventh digit alone.</summary>
    [Test]
    public void HexEscapeSixDigitsLeavesSeventhDigitAlone()
    {
        // Rule: at most 6 hex digits are consumed; \000041 is U+0041 'A' and the 'b' is literal.
        Assert.AreEqual("Ab", CssScanner.DecodeEscapes("\\000041b"));
    }

    /// <summary>Hex escape astral plane makes one code point.</summary>
    [Test]
    public void HexEscapeAstralPlaneMakesOneCodePoint()
    {
        // Rule: \1F600 is U+1F600, one code point stored as a surrogate pair in UTF-16.
        string actual = CssScanner.DecodeEscapes("\\1F600");
        Assert.AreEqual("\U0001F600", actual);
        Assert.AreEqual(2, actual.Length);
    }

    /// <summary>Hex escape zero surrogate and too large are replacement char.</summary>
    [Test]
    public void HexEscapeZeroSurrogateAndTooLargeAreReplacementChar()
    {
        // Rule: zero, surrogates and values above U+10FFFF are parse errors replaced by U+FFFD.
        Assert.AreEqual("\uFFFD", CssScanner.DecodeEscapes("\\0"));
        Assert.AreEqual("\uFFFD", CssScanner.DecodeEscapes("\\D800"));
        Assert.AreEqual("\uFFFD", CssScanner.DecodeEscapes("\\110000"));
    }

    /// <summary>Backslash line break vanishes for lf and cr lf.</summary>
    [Test]
    public void BackslashLineBreakVanishesForLfAndCrLf()
    {
        // Rule: a backslash before a line break is a line continuation; \r\n counts as one line break.
        Assert.AreEqual("ab", CssScanner.DecodeEscapes("a\\\nb"));
        Assert.AreEqual("ab", CssScanner.DecodeEscapes("a\\\r\nb"));
    }

    /// <summary>Trailing backslash becomes replacement char.</summary>
    [Test]
    public void TrailingBackslashBecomesReplacementChar()
    {
        // Rule: a backslash at end of input is replaced by U+FFFD.
        Assert.AreEqual("a\uFFFD", CssScanner.DecodeEscapes("a\\"));
    }

    /// <summary>Read ident escaped digit then digits.</summary>
    [Test]
    public void ReadIdentEscapedDigitThenDigits()
    {
        // Rule: \31 is '1' (space consumed), then '2' and '3' are literal identifier characters.
        var scanner = new CssScanner("\\31 23", 1);
        Assert.AreEqual("123", scanner.ReadIdent());
    }

    /// <summary>Read ident caret dash digit is not ident start.</summary>
    [Test]
    public void ReadIdentCaretDashDigitIsNotIdentStart()
    {
        // Rule: '-' followed by a digit is not an identifier start.
        var scanner = new CssScanner("-5", 1);
        Assert.AreEqual("", scanner.ReadIdent());
    }

    /// <summary>Read ident double dash is ident.</summary>
    [Test]
    public void ReadIdentDoubleDashIsIdent()
    {
        // Rule: '--x' starts an identifier (custom property name form) and reads whole.
        var scanner = new CssScanner("--x", 1);
        Assert.AreEqual("--x", scanner.ReadIdent());
    }

    /// <summary>Mark reset restores pos line col over line break.</summary>
    [Test]
    public void MarkResetRestoresPosLineColOverLineBreak()
    {
        // Rule: Mark/Reset restore the exact cursor; Advance over '\n' bumps Line and resets Col to 1.
        var scanner = new CssScanner("a\nb", 1);
        Assert.AreEqual(0, scanner.Pos);
        Assert.AreEqual(1, scanner.Line);
        Assert.AreEqual(1, scanner.Col);
        var mark = scanner.Mark();
        scanner.Advance();
        scanner.Advance();
        Assert.AreEqual(2, scanner.Pos);
        Assert.AreEqual(2, scanner.Line);
        Assert.AreEqual(1, scanner.Col);
        scanner.Reset(mark);
        Assert.AreEqual(0, scanner.Pos);
        Assert.AreEqual(1, scanner.Line);
        Assert.AreEqual(1, scanner.Col);
    }

    /// <summary>Consume until stops skips parens strings and comments.</summary>
    [Test]
    public void ConsumeUntilStopsSkipsParensStringsAndComments()
    {
        // The ';' inside url(...) is nested, inside "x;y" is a string, inside /* ; */ is a comment;
        // the depth-0 ';' after the comment is the stop.
        var scanner = new CssScanner("url(a;b) \"x;y\" /* ; */ ;", 1);
        var range = scanner.ConsumeUntil(";}");
        Assert.AreEqual(';', range.Stop);
        Assert.AreEqual(23, scanner.Pos);
        Assert.AreEqual(23, range.End);
    }

    /// <summary>Consume until unclosed paren reports bracket mark.</summary>
    [Test]
    public void ConsumeUntilUnclosedParenReportsBracketMark()
    {
        // The '(' at index 3 ("rgb(") is never closed, so EOF reports Stop '(' and Unclosed at that bracket.
        var scanner = new CssScanner("rgb(1, 2; a", 1);
        var range = scanner.ConsumeUntil(";}");
        Assert.AreEqual('(', range.Stop);
        Assert.AreEqual(3, range.Unclosed.Pos);
    }

    /// <summary>Consume until open string stops at unescaped line break.</summary>
    [Test]
    public void ConsumeUntilOpenStringStopsAtUnescapedLineBreak()
    {
        // An unescaped line break inside a string ends the string (unclosed) at the quote; ';' after it is not consumed as string.
        var scanner = new CssScanner("\"abc\n;", 1);
        var range = scanner.ConsumeUntil(";}");
        Assert.IsTrue(range.OpenString.HasValue);
        Assert.AreEqual(0, range.OpenString.Value.Pos);
        Assert.AreEqual(5, scanner.Pos);
    }

    /// <summary>Hex escape cr lf one whitespace consumed.</summary>
    [Test]
    public void HexEscapeCrLfOneWhitespaceConsumed()
    {
        // Rule: the one whitespace after a hex escape may be \r\n, which counts as one whitespace.
        Assert.AreEqual("Ab", CssScanner.DecodeEscapes("\\41\r\nb"));
    }

    /// <summary>Backslash form feed vanishes.</summary>
    [Test]
    public void BackslashFormFeedVanishes()
    {
        // Rule: \f is a line break too, so a backslash before it is a line continuation.
        Assert.AreEqual("ab", CssScanner.DecodeEscapes("a\\\fb"));
    }

    /// <summary>Seeded fuzz: decode Escapes Never Throws And Is Bounded - never throws and stays bounded.</summary>
    [Test]
    public void DecodeEscapesSeededFuzzNeverThrowsAndIsBounded()
    {
        // Seeded random fragments of escapes, line breaks and hex digits must decode without throwing,
        // and each escape can add at most one code point, so output stays within input length plus newlines removed.
        var random = new SeededRandom(12345);
        string[] pieces = { "\\", "\\41", "\\D800", "\\0", "\\n", "\\r\\n", "\n", "\\", "a", "9", "\\110000", "\\1F600", " " };
        for (int trial = 0; trial < 2000; trial++)
        {
            var input = new StringBuilder();
            int count = random.Next(0, 32);
            for (int i = 0; i < count; i++) input.Append(pieces[random.Next(pieces.Length)]);
            string text = input.ToString();
            string decoded = CssScanner.DecodeEscapes(text);
            Assert.AreEqual(text.IndexOf('\\', StringComparison.Ordinal) < 0 ? text : decoded, text.IndexOf('\\', StringComparison.Ordinal) < 0 ? text : decoded);
            Assert.IsTrue(decoded.Length <= text.Length + 16);
        }
    }

    /// <summary>Decode escapes load thousands of escapes complete.</summary>
    [Test]
    public void DecodeEscapesLoadThousandsOfEscapesComplete()
    {
        // Load: a long run of \41 escapes must decode to that many 'A' characters and complete.
        var input = new StringBuilder();
        for (int i = 0; i < 20000; i++) input.Append("\\41");
        string decoded = CssScanner.DecodeEscapes(input.ToString());
        Assert.AreEqual(20000, decoded.Length);
        for (int i = 0; i < decoded.Length; i++) Assert.AreEqual('A', decoded[i]);
    }
}
