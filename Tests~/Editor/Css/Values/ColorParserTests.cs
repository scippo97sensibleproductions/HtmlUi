using System;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards colour formats because a misread channel shifts every painted pixel.</summary>
[TestFixture]
internal sealed class ColorParserTests
{
    private static ValueContext Ctx() => new ValueContext(16f, 16f, 800f, 600f, new Color4(0.2f, 0.4f, 0.6f, 1f));

    /// <summary>Hex short.</summary>
    [Test]
    public void HexShort()
    {
        Assert.IsTrue(ColorParser.TryParse("#fff", Ctx(), out Color4 c));
        Assert.AreEqual(1f, c.R, 0.001f);
        Assert.AreEqual(1f, c.A, 0.001f);
    }

    /// <summary>Hex short alpha.</summary>
    [Test]
    public void HexShortAlpha()
    {
        Assert.IsTrue(ColorParser.TryParse("#0008", Ctx(), out Color4 c));
        Assert.AreEqual(0x88 / 255f, c.A, 0.001f);
    }

    /// <summary>Hex long.</summary>
    [Test]
    public void HexLong()
    {
        Assert.IsTrue(ColorParser.TryParse("#FFD166", Ctx(), out Color4 c));
        Assert.AreEqual(1f, c.R, 0.001f);
        Assert.AreEqual(209f / 255f, c.G, 0.001f);
        Assert.AreEqual(102f / 255f, c.B, 0.001f);
    }

    /// <summary>Hex long alpha.</summary>
    [Test]
    public void HexLongAlpha()
    {
        Assert.IsTrue(ColorParser.TryParse("#FFD16680", Ctx(), out Color4 c));
        Assert.AreEqual(128f / 255f, c.A, 0.001f);
    }

    /// <summary>Rgb comma.</summary>
    [Test]
    public void RgbComma()
    {
        Assert.IsTrue(ColorParser.TryParse("rgb(255, 0, 128)", Ctx(), out Color4 c));
        Assert.AreEqual(0.5f, c.B, 0.002f);
        Assert.AreEqual(1f, c.A, 0.001f);
    }

    /// <summary>Rgba comma.</summary>
    [Test]
    public void RgbaComma()
    {
        Assert.IsTrue(ColorParser.TryParse("rgba(255,255,255,.11)", Ctx(), out Color4 c));
        Assert.AreEqual(0.11f, c.A, 0.001f);
    }

    /// <summary>Rgb space slash.</summary>
    [Test]
    public void RgbSpaceSlash()
    {
        Assert.IsTrue(ColorParser.TryParse("rgb(255 0 0 / 50%)", Ctx(), out Color4 c));
        Assert.AreEqual(1f, c.R, 0.001f);
        Assert.AreEqual(0.5f, c.A, 0.001f);
    }

    /// <summary>Rgb percent.</summary>
    [Test]
    public void RgbPercent()
    {
        Assert.IsTrue(ColorParser.TryParse("rgb(100%, 50%, 0%)", Ctx(), out Color4 c));
        Assert.AreEqual(1f, c.R, 0.001f);
        Assert.AreEqual(0.5f, c.G, 0.001f);
    }

    /// <summary>Hsl comma.</summary>
    [Test]
    public void HslComma()
    {
        Assert.IsTrue(ColorParser.TryParse("hsl(0, 100%, 50%)", Ctx(), out Color4 c));
        Assert.AreEqual(1f, c.R, 0.001f);
        Assert.AreEqual(0f, c.G, 0.001f);
    }

    /// <summary>Hsl space slash.</summary>
    [Test]
    public void HslSpaceSlash()
    {
        Assert.IsTrue(ColorParser.TryParse("hsl(120 100% 25% / 0.5)", Ctx(), out Color4 c));
        Assert.AreEqual(0f, c.R, 0.001f);
        Assert.AreEqual(0.5f, c.A, 0.001f);
    }

    /// <summary>Named and special.</summary>
    [Test]
    public void NamedAndSpecial()
    {
        Assert.IsTrue(ColorParser.TryParse("rebeccapurple", Ctx(), out Color4 c));
        Assert.AreEqual(0x66 / 255f, c.R, 0.001f);
        Assert.IsTrue(ColorParser.TryParse("transparent", Ctx(), out Color4 t));
        Assert.AreEqual(0f, t.A, 0.001f);
        Assert.IsTrue(ColorParser.TryParse("currentColor", Ctx(), out Color4 cur));
        Assert.AreEqual(0.2f, cur.R, 0.001f);
    }

    /// <summary>All named present.</summary>
    [Test]
    public void AllNamedPresent()
    {
        Assert.AreEqual(148, NamedColors.All.Count);
    }

    /// <summary>Bad colors fail.</summary>
    [Test]
    public void BadColorsFail()
    {
        Assert.IsFalse(ColorParser.TryParse("#12", Ctx(), out _));
        Assert.IsFalse(ColorParser.TryParse("#gggggg", Ctx(), out _));
        Assert.IsFalse(ColorParser.TryParse("rgb(1,2)", Ctx(), out _));
        Assert.IsFalse(ColorParser.TryParse("rgb(1 2)", Ctx(), out _));
        Assert.IsFalse(ColorParser.TryParse("notacolor", Ctx(), out _));
        Assert.IsFalse(ColorParser.TryParse("hsl(0, 100, 50%)", Ctx(), out _));
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(99);
        string alphabet = "#0123456789abcdefABCDEFrrggbbhsl(),.% /-";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 28);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => ColorParser.TryParse(input, Ctx(), out _));
        }
    }
}
