using System;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards length arithmetic because every box size flows through these conversions.</summary>
[TestFixture]
internal sealed class LengthParserTests
{
    /// <summary>Ctx.</summary>
    private static ValueContext Ctx() => new ValueContext(20f, 16f, 1920f, 1080f, Color4.Black);

    /// <summary>Px parses.</summary>
    [Test]
    public void PxParses()
    {
        Assert.IsTrue(LengthParser.TryParse("12px", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(12f, len.Px, 0.001f);
        Assert.AreEqual(LengthKind.Value, len.Kind);
    }

    /// <summary>Percent parses.</summary>
    [Test]
    public void PercentParses()
    {
        Assert.IsTrue(LengthParser.TryParse("50%", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(50f, len.Percent, 0.001f);
    }

    /// <summary>Em uses font size.</summary>
    [Test]
    public void EmUsesFontSize()
    {
        Assert.IsTrue(LengthParser.TryParse("2em", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(40f, len.Px, 0.001f);
    }

    /// <summary>Rem uses root size.</summary>
    [Test]
    public void RemUsesRootSize()
    {
        Assert.IsTrue(LengthParser.TryParse("2rem", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(32f, len.Px, 0.001f);
    }

    /// <summary>Vw uses viewport width.</summary>
    [Test]
    public void VwUsesViewportWidth()
    {
        Assert.IsTrue(LengthParser.TryParse("50vw", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(960f, len.Px, 0.001f);
    }

    /// <summary>Vh uses viewport height.</summary>
    [Test]
    public void VhUsesViewportHeight()
    {
        Assert.IsTrue(LengthParser.TryParse("50vh", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(540f, len.Px, 0.001f);
    }

    /// <summary>Vmin and vmax.</summary>
    [Test]
    public void VminAndVmax()
    {
        Assert.IsTrue(LengthParser.TryParse("10vmin", Ctx(), LengthKeywords.Auto, true, out Length a));
        Assert.AreEqual(108f, a.Px, 0.001f);
        Assert.IsTrue(LengthParser.TryParse("10vmax", Ctx(), LengthKeywords.Auto, true, out Length b));
        Assert.AreEqual(192f, b.Px, 0.001f);
    }

    /// <summary>Zero without unit.</summary>
    [Test]
    public void ZeroWithoutUnit()
    {
        Assert.IsTrue(LengthParser.TryParse("0", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(Length.Zero, len);
    }

    /// <summary>Auto and keywords.</summary>
    [Test]
    public void AutoAndKeywords()
    {
        Assert.IsTrue(LengthParser.TryParse("auto", Ctx(), LengthKeywords.Auto, true, out Length auto));
        Assert.AreEqual(LengthKind.Auto, auto.Kind);
        Assert.IsFalse(LengthParser.TryParse("none", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("max-content", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsTrue(LengthParser.TryParse("min-content", Ctx(), LengthKeywords.ContentSizes, true, out Length min));
        Assert.AreEqual(LengthKind.MinContent, min.Kind);
        Assert.IsTrue(LengthParser.TryParse("max-content", Ctx(), LengthKeywords.ContentSizes, true, out Length max));
        Assert.AreEqual(LengthKind.MaxContent, max.Kind);
    }

    /// <summary>Auto rejected when not allowed.</summary>
    [Test]
    public void AutoRejectedWhenNotAllowed()
    {
        Assert.IsFalse(LengthParser.TryParse("auto", Ctx(), LengthKeywords.Nothing, true, out _));
    }

    /// <summary>Percent rejected when not allowed.</summary>
    [Test]
    public void PercentRejectedWhenNotAllowed()
    {
        Assert.IsFalse(LengthParser.TryParse("50%", Ctx(), LengthKeywords.Auto, false, out _));
    }

    /// <summary>Calc mixes px and percent.</summary>
    [Test]
    public void CalcMixesPxAndPercent()
    {
        Assert.IsTrue(LengthParser.TryParse("calc(100% - 10px)", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(-10f, len.Px, 0.001f);
        Assert.AreEqual(100f, len.Percent, 0.001f);
    }

    /// <summary>Calc precedence.</summary>
    [Test]
    public void CalcPrecedence()
    {
        Assert.IsTrue(LengthParser.TryParse("calc(2px + 3px * 4)", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(14f, len.Px, 0.001f);
    }

    /// <summary>Calc parentheses and division.</summary>
    [Test]
    public void CalcParenthesesAndDivision()
    {
        Assert.IsTrue(LengthParser.TryParse("calc((10px + 20px) / 3)", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(10f, len.Px, 0.001f);
    }

    /// <summary>Bad lengths fail.</summary>
    [Test]
    public void BadLengthsFail()
    {
        Assert.IsFalse(LengthParser.TryParse("", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("abc", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("12", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("12zz", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("calc(10px +)", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("calc(10px / 0)", Ctx(), LengthKeywords.Auto, true, out _));
    }

    /// <summary>Numbers angles times.</summary>
    [Test]
    public void NumbersAnglesTimes()
    {
        Assert.IsTrue(LengthParser.TryParseNumber("-2.5", out float n));
        Assert.AreEqual(-2.5f, n, 0.001f);
        Assert.IsFalse(LengthParser.TryParseNumber("nan", out _));
        Assert.IsTrue(LengthParser.TryParseAngle("90deg", out float deg));
        Assert.AreEqual(90f, deg, 0.001f);
        Assert.IsTrue(LengthParser.TryParseAngle("0.25turn", out float turn));
        Assert.AreEqual(90f, turn, 0.001f);
        Assert.IsTrue(LengthParser.TryParseAngle("3.14159rad", out float rad));
        Assert.AreEqual(180f, rad, 0.01f);
        Assert.IsTrue(LengthParser.TryParseTime("250ms", out float ms));
        Assert.AreEqual(0.25f, ms, 0.001f);
        Assert.IsTrue(LengthParser.TryParseTime("1.5s", out float s));
        Assert.AreEqual(1.5f, s, 0.001f);
        Assert.IsFalse(LengthParser.TryParseTime("0", out _));
    }

    /// <summary>Calc requires spaced operators.</summary>
    [Test]
    public void CalcRequiresSpacedOperators()
    {
        Assert.IsFalse(LengthParser.TryParse("calc(10px -5px)", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsFalse(LengthParser.TryParse("calc(1px+2px)", Ctx(), LengthKeywords.Auto, true, out _));
        Assert.IsTrue(LengthParser.TryParse("calc(10px - 5px)", Ctx(), LengthKeywords.Auto, true, out Length len));
        Assert.AreEqual(5f, len.Px, 0.001f);
    }

    /// <summary>Calc deep nesting fails.</summary>
    [Test]
    public void CalcDeepNestingFails()
    {
        string deep = "calc(" + new string('(', 40) + "1px" + new string(')', 40) + ")";
        Assert.IsFalse(LengthParser.TryParse(deep, Ctx(), LengthKeywords.Auto, true, out _));
    }

    /// <summary>Calc percent rejected when not allowed.</summary>
    [Test]
    public void CalcPercentRejectedWhenNotAllowed()
    {
        Assert.IsFalse(LengthParser.TryParse("calc(100% - 10px)", Ctx(), LengthKeywords.Auto, false, out _));
    }

    /// <summary>Keywords rejected when auto not allowed.</summary>
    [Test]
    public void KeywordsRejectedWhenAutoNotAllowed()
    {
        Assert.IsFalse(LengthParser.TryParse("none", Ctx(), LengthKeywords.Nothing, true, out _));
        Assert.IsFalse(LengthParser.TryParse("min-content", Ctx(), LengthKeywords.Nothing, true, out _));
        Assert.IsFalse(LengthParser.TryParse("max-content", Ctx(), LengthKeywords.Nothing, true, out _));
    }

    /// <summary>Em with zero font size is zero.</summary>
    [Test]
    public void EmWithZeroFontSizeIsZero()
    {
        var ctx = new ValueContext(0f, 0f, 800f, 600f, Color4.Black);
        Assert.IsTrue(LengthParser.TryParse("2em", ctx, LengthKeywords.Auto, true, out Length em));
        Assert.AreEqual(0f, em.Px, 0.001f);
        Assert.IsTrue(LengthParser.TryParse("2rem", ctx, LengthKeywords.Auto, true, out Length rem));
        Assert.AreEqual(0f, rem.Px, 0.001f);
        Assert.IsTrue(LengthParser.TryParse("calc(1em + 1px)", ctx, LengthKeywords.Auto, true, out Length calc));
        Assert.AreEqual(1f, calc.Px, 0.001f);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(1234);
        string alphabet = "0123456789.pxem%calc()-+*/ abcdegturns";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 24);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => LengthParser.TryParse(input, Ctx(), LengthKeywords.Auto, true, out _));
            Assert.DoesNotThrow(() => LengthParser.TryParseAngle(input, out _));
            Assert.DoesNotThrow(() => LengthParser.TryParseTime(input, out _));
            Assert.DoesNotThrow(() => LengthParser.TryParseNumber(input, out _));
        }
    }
}
