using System;
using System.Diagnostics;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>Feeds shuffled pieces of CSS to the parsers: they never throw or hang, and point at places inside the text.</summary>
[TestFixture]
internal class DamagedCssTests
{
    private static readonly string[] Pieces =
    [
        "p", ".a", "#b", "[x='1']", "::before", ":not(", ":has(>", ":is(,", ":nth-child(2n+", "*", ">", "+", "~", ",", " ", "\n", "{", "}", "(", ")",
        "[", "]", ";", ":", "color", "red", "--x", "url(", "\"", "'", "\\", "\\41 ", "/*", "*/", "!important", "@media", "@media (min-width: 1px)",
        "@keyframes k", "50%", "from", "@font-face", "src", "@import", "@", "1px", "-", "\u00e9", "\ud83d", "<", "\0", "\r\n",
    ];

    /// <summary>Shuffled pieces.</summary>
    [Test]
    public void ShuffledPieces()
    {
        var random = new SeededRandom(4711);
        for (int trial = 0; trial < 2000; trial++)
        {
            string text = string.Concat(Enumerable.Range(0, random.Next(1, 40)).Select(_ => Pieces[random.Next(Pieces.Length)]));
            var bag = new DiagnosticBag();
            var watch = Stopwatch.StartNew();
            CssParser.Parse(text, "t.css", 1, bag);
            SelectorParser.Parse(text, "t.css", 1, bag);
            Assert.Less(watch.ElapsedMilliseconds, 500, text);
            int lines = text.Count(c => c == '\n') + 1;
            foreach (var item in bag.Items)
            {
                Assert.That(item.Line, Is.InRange(1, lines), $"{item.Message} in {text}");
                Assert.That(item.Column, Is.InRange(1, text.Length + 1), $"{item.Message} in {text}");
            }
        }
    }
}
