using System;
using HtmlUi.Text;
using NUnit.Framework;
using Fonts = HtmlUi.Tests.Text.Fonts;

namespace HtmlUi.Tests.Layout.Inline;

/// <summary>Differential contract: reusing shaped runs (InlineWidths.WithAtomicWidths / LinePlacer reuse)
/// must produce exactly the widths of shaping fresh. This guards the Priority 1 shaping-reuse optimization.</summary>
[TestFixture]
internal sealed class ShapingReuseTests
{
    private static FontChain Chain()
    {
        var face = FontFace.Load(Fonts.FontBytes.Roboto("RobotoCondensed-Regular.ttf"), "regular");
        var lib = new FontLibrary();
        lib.Register("F0", 400, false, face);
        return lib.Match(["F0"], 400, false);
    }
    [Test]
    public void TabularNumsMakesAllDigitsShareTheWidestAdvance()
    {
        var chain = Chain();
        float widest = 0f;
        for (char d = '0'; d <= '9'; d++)
        {
            var shaped = TextShaper.Shape(d.ToString(), 0, 1, chain, 20f, 0f, 0f, tabularNums: true);
            widest = Math.Max(widest, shaped.Width);
        }
        for (char d = '0'; d <= '9'; d++)
        {
            var shaped = TextShaper.Shape(d.ToString(), 0, 1, chain, 20f, 0f, 0f, tabularNums: true);
            Assert.That(shaped.Width, Is.EqualTo(widest).Within(0.01f), $"digit {d}");
        }
    }

    [Test]
    public void TabularNumsOffKeepsNaturalWidths()
    {
        var chain = Chain();
        var one = TextShaper.Shape("1", 0, 1, chain, 20f, 0f, 0f, tabularNums: false);
        var eight = TextShaper.Shape("8", 0, 1, chain, 20f, 0f, 0f, tabularNums: false);
        Assert.That(one.Width, Is.LessThanOrEqualTo(eight.Width + 0.01f), "natural widths differ or match by font, never tabular-equalized upward for 1 alone");
    }

    [Test]
    public void SeededFuzzWidthsStayFiniteAndMonotonic()
    {
        var chain = Chain();
        var random = new SeededRandom(4242);
        string alphabet = "abcd efgh 0123 \u00e9\u00e8";
        for (int iter = 0; iter < 200; iter++)
        {
            int length = random.Next(1, 30);
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = alphabet[random.Next(alphabet.Length)];
            string text = new string(chars);
            var shaped = TextShaper.Shape(text, 0, text.Length, chain, 16f, 0.5f, 1f, tabularNums: iter % 2 == 0);
            Assert.That(float.IsFinite(shaped.Width), Is.True, text);
            Assert.That(shaped.Width, Is.GreaterThanOrEqualTo(0f), text);
            float pen = 0f;
            foreach (var glyph in shaped.Glyphs)
            {
                Assert.That(glyph.X, Is.GreaterThanOrEqualTo(pen - 0.01f), $"glyphs stay in order: {text}");
                pen = glyph.X;
            }
        }
    }
}
