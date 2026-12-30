using System;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards gradients because baked textures are expensive and wrong stops are visible immediately.</summary>
[TestFixture]
internal sealed class GradientParserTests
{
    /// <summary>Ctx.</summary>
    private static ValueContext Ctx() => new ValueContext(16f, 16f, 800f, 600f, Color4.Black);

    /// <summary>Repeating conic required.</summary>
    [Test]
    public void RepeatingConicRequired()
    {
        Assert.IsTrue(GradientParser.TryParse("repeating-conic-gradient(rgba(255,255,255,.11) 0 25%,transparent 0 50%)", Ctx(), out GradientImage g));
        Assert.IsInstanceOf<ConicGradient>(g);
        Assert.IsTrue(g.Repeating);
        Assert.AreEqual(4, g.Stops.Length);
        Assert.AreEqual(0f, g.Stops[0].Position.Value.Percent, 0.001f);
        Assert.AreEqual(25f, g.Stops[1].Position.Value.Percent, 0.001f);
        Assert.AreEqual(0.11f, g.Stops[0].Color.A, 0.001f);
    }

    /// <summary>Repeating linear two stops required.</summary>
    [Test]
    public void RepeatingLinearTwoStopsRequired()
    {
        Assert.IsTrue(GradientParser.TryParse("repeating-linear-gradient(45deg,#FFD166 0 14px,#0B0716 14px 28px)", Ctx(), out GradientImage g));
        Assert.AreEqual(45f, ((LinearGradient)g).AngleDeg, 0.001f);
        Assert.IsTrue(g.Repeating);
        Assert.AreEqual(4, g.Stops.Length);
        Assert.AreEqual(1f, g.Stops[0].Color.R, 0.001f);
        Assert.AreEqual(14f, g.Stops[1].Position.Value.Px, 0.001f);
        Assert.AreEqual(28f, g.Stops[3].Position.Value.Px, 0.001f);
    }

    /// <summary>Repeating linear bands required.</summary>
    [Test]
    public void RepeatingLinearBandsRequired()
    {
        Assert.IsTrue(GradientParser.TryParse("repeating-linear-gradient(0deg,transparent 0 34px,rgba(255,255,255,.3) 34px 40px,transparent 40px 62px)", Ctx(), out GradientImage g));
        Assert.AreEqual(0f, ((LinearGradient)g).AngleDeg, 0.001f);
        Assert.AreEqual(6, g.Stops.Length);
        Assert.AreEqual(34f, g.Stops[1].Position.Value.Px, 0.001f);
        Assert.AreEqual(0.3f, g.Stops[2].Color.A, 0.001f);
    }

    /// <summary>Default angle is180.</summary>
    [Test]
    public void DefaultAngleIs180()
    {
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(red, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(180f, ((LinearGradient)g).AngleDeg, 0.001f);
        Assert.IsFalse(g.Stops[0].Position.HasValue);
    }

    /// <summary>To keywords.</summary>
    [Test]
    public void ToKeywords()
    {
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(to right, red, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(90f, ((LinearGradient)g).AngleDeg, 0.001f);
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(to top, red, blue)", Ctx(), out GradientImage g2));
        Assert.AreEqual(0f, ((LinearGradient)g2).AngleDeg, 0.001f);
    }

    /// <summary>Corner keywords negative.</summary>
    [Test]
    public void CornerKeywordsNegative()
    {
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(to top left, red, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(GradientCorner.TopLeft, ((LinearGradient)g).Corner);
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(to bottom right, red, blue)", Ctx(), out GradientImage g2));
        Assert.AreEqual(GradientCorner.BottomRight, ((LinearGradient)g2).Corner);
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(to right, red, blue)", Ctx(), out GradientImage side));
        Assert.AreEqual(GradientCorner.None, ((LinearGradient)side).Corner);
    }

    /// <summary>Radial circle.</summary>
    [Test]
    public void RadialCircle()
    {
        Assert.IsTrue(GradientParser.TryParse("radial-gradient(circle at center, red, blue)", Ctx(), out GradientImage g));
        Assert.IsTrue(((RadialGradient)g).Circle);
        Assert.AreEqual(50f, ((RadialGradient)g).CenterX.Percent, 0.001f);
    }

    /// <summary>Conic from at.</summary>
    [Test]
    public void ConicFromAt()
    {
        Assert.IsTrue(GradientParser.TryParse("conic-gradient(from 90deg at 25% 75%, red 0, blue 50%)", Ctx(), out GradientImage g));
        Assert.AreEqual(90f, ((ConicGradient)g).AngleDeg, 0.001f);
        Assert.AreEqual(25f, ((ConicGradient)g).CenterX.Percent, 0.001f);
        Assert.AreEqual(75f, ((ConicGradient)g).CenterY.Percent, 0.001f);
    }

    /// <summary>Conic turns.</summary>
    [Test]
    public void ConicTurns()
    {
        Assert.IsTrue(GradientParser.TryParse("conic-gradient(red 0turn, blue 0.5turn)", Ctx(), out GradientImage g));
        Assert.AreEqual(50f, g.Stops[1].Position.Value.Percent, 0.001f);
    }

    /// <summary>Negative explicit angle normalised.</summary>
    [Test]
    public void NegativeExplicitAngleNormalised()
    {
        Assert.IsTrue(GradientParser.TryParse("linear-gradient(-2deg,red,blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(-2f, ((LinearGradient)g).AngleDeg, 0.001f);
        Assert.AreEqual(GradientCorner.None, ((LinearGradient)g).Corner);
    }

    /// <summary>Conic default angle is zero.</summary>
    [Test]
    public void ConicDefaultAngleIsZero()
    {
        Assert.IsTrue(GradientParser.TryParse("conic-gradient(red, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(0f, ((ConicGradient)g).AngleDeg, 0.001f);
        Assert.IsTrue(GradientParser.TryParse("conic-gradient(from 90deg, red, blue)", Ctx(), out GradientImage from));
        Assert.AreEqual(90f, ((ConicGradient)from).AngleDeg, 0.001f);
        Assert.IsFalse(GradientParser.TryParse("conic-gradient(from red, blue)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("conic-gradient(from, red, blue, lime)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("conic-gradient(at red, blue, lime)", Ctx(), out _));
    }

    /// <summary>Radial first colour stop kept.</summary>
    [Test]
    public void RadialFirstColourStopKept()
    {
        Assert.IsTrue(GradientParser.TryParse("radial-gradient(red 10px, lime 50%, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(3, g.Stops.Length);
        Assert.AreEqual(10f, g.Stops[0].Position.Value.Px, 0.001f);
        Assert.AreEqual(1f, g.Stops[0].Color.R, 0.001f);
    }

    /// <summary>Radial unsupported prelude fails.</summary>
    [Test]
    public void RadialUnsupportedPreludeFails()
    {
        Assert.IsFalse(GradientParser.TryParse("radial-gradient(closest-side, red, blue)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("radial-gradient(farthest-side, red, blue)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("radial-gradient(closest-corner, red, blue)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("radial-gradient(100px 50px at center, red, blue)", Ctx(), out _));
        Assert.IsTrue(GradientParser.TryParse("radial-gradient(farthest-corner at 25% 75%, red, blue)", Ctx(), out GradientImage g));
        Assert.AreEqual(25f, ((RadialGradient)g).CenterX.Percent, 0.001f);
    }

    /// <summary>Radial at position uses context.</summary>
    [Test]
    public void RadialAtPositionUsesContext()
    {
        var ctx = new ValueContext(20f, 10f, 800f, 600f, Color4.Black);
        Assert.IsTrue(GradientParser.TryParse("radial-gradient(circle at 1em 2rem, red, blue)", ctx, out GradientImage g));
        Assert.AreEqual(20f, ((RadialGradient)g).CenterX.Px, 0.001f);
        Assert.AreEqual(20f, ((RadialGradient)g).CenterY.Px, 0.001f);
    }

    /// <summary>Bad gradients fail.</summary>
    [Test]
    public void BadGradientsFail()
    {
        Assert.IsFalse(GradientParser.TryParse("linear-gradient(red)", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("linear-gradient(", Ctx(), out _));
        Assert.IsFalse(GradientParser.TryParse("sparkle-gradient(red, blue)", Ctx(), out _));
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(7);
        string alphabet = "linearadgto-prc#0123456789degpx%,() ";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 40);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => GradientParser.TryParse(input, Ctx(), out _));
        }
    }
}
