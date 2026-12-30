using System.Collections.Immutable;
using System;
using NUnit.Framework;
using HtmlUi.Css;

namespace HtmlUi.Tests.Css.Values;

/// <summary>Guards background and shadow shorthand because layers paint in list order and a swap is costly to detect.</summary>
[TestFixture]
internal sealed class BackgroundShadowParserTests
{
    /// <summary>Ctx.</summary>
    private static ValueContext Ctx() => new ValueContext(16f, 16f, 800f, 600f, Color4.Black);

    /// <summary>Images URL and gradient.</summary>
    [Test]
    public void ImagesUrlAndGradient()
    {
        Assert.IsTrue(BackgroundParser.TryParseImages("url(a.png), linear-gradient(red, blue)", Ctx(), out ImmutableArray<CssImage> images));
        Assert.AreEqual(2, images.Length);
        Assert.IsInstanceOf<UrlImage>(images[0]);
        Assert.AreEqual("a.png", ((UrlImage)images[0]).Address);
        Assert.IsInstanceOf<GradientImage>(images[1]);
    }

    /// <summary>Sizes variants.</summary>
    [Test]
    public void SizesVariants()
    {
        Assert.IsTrue(BackgroundParser.TryParseSizes("cover, 100px 50%, auto", Ctx(), out var sizes));
        Assert.AreEqual(BackgroundSizeMode.Cover, sizes[0].Mode);
        Assert.AreEqual(BackgroundSizeMode.Explicit, sizes[1].Mode);
        Assert.AreEqual(100f, sizes[1].X.Px, 0.001f);
        Assert.AreEqual(50f, sizes[1].Y.Percent, 0.001f);
        Assert.AreEqual(BackgroundSizeMode.Auto, sizes[2].Mode);
    }

    /// <summary>Positions variants.</summary>
    [Test]
    public void PositionsVariants()
    {
        Assert.IsTrue(BackgroundParser.TryParsePositions("left top, center, 10px 20%", Ctx(), out var pos));
        Assert.AreEqual(0f, pos[0].X.Percent, 0.001f);
        Assert.AreEqual(0f, pos[0].Y.Percent, 0.001f);
        Assert.AreEqual(50f, pos[1].X.Percent, 0.001f);
        Assert.AreEqual(10f, pos[2].X.Px, 0.001f);
        Assert.AreEqual(20f, pos[2].Y.Percent, 0.001f);
    }

    /// <summary>Position keyword pairs.</summary>
    [Test]
    public void PositionKeywordPairs()
    {
        // left/right = 0/100, top/bottom = 0/100, center = 50 on its axis.
        (string Input, bool Ok, float X, float Y)[] cases =
        [
            ("left left", false, 0f, 0f),
            ("left right", false, 0f, 0f),
            ("left top", true, 0f, 0f),
            ("left bottom", true, 0f, 100f),
            ("left center", true, 0f, 50f),
            ("right left", false, 0f, 0f),
            ("right right", false, 0f, 0f),
            ("right top", true, 100f, 0f),
            ("right bottom", true, 100f, 100f),
            ("right center", true, 100f, 50f),
            ("top left", true, 0f, 0f),
            ("top right", true, 100f, 0f),
            ("top top", false, 0f, 0f),
            ("top bottom", false, 0f, 0f),
            ("top center", true, 50f, 0f),
            ("bottom left", true, 0f, 100f),
            ("bottom right", true, 100f, 100f),
            ("bottom top", false, 0f, 0f),
            ("bottom bottom", false, 0f, 0f),
            ("bottom center", true, 50f, 100f),
            ("center left", true, 0f, 50f),
            ("center right", true, 100f, 50f),
            ("center top", true, 50f, 0f),
            ("center bottom", true, 50f, 100f),
            ("center center", true, 50f, 50f),
        ];
        foreach (var c in cases)
        {
            bool ok = BackgroundParser.TryParsePositions(c.Input, Ctx(), out var pos);
            Assert.AreEqual(c.Ok, ok, c.Input);
            if (c.Ok)
            {
                Assert.AreEqual(c.X, pos[0].X.Percent, 0.001f, c.Input + " x");
                Assert.AreEqual(c.Y, pos[0].Y.Percent, 0.001f, c.Input + " y");
            }
        }
        Assert.IsFalse(BackgroundParser.TryParsePositions("50% left", Ctx(), out _));
    }

    /// <summary>Right offset position.</summary>
    [Test]
    public void RightOffsetPosition()
    {
        Assert.IsTrue(BackgroundParser.TryParsePositions("right 10px top 5px", Ctx(), out var pos));
        Assert.AreEqual(100f, pos[0].X.Percent, 0.001f);
        Assert.AreEqual(-10f, pos[0].X.Px, 0.001f);
        Assert.AreEqual(5f, pos[0].Y.Px, 0.001f);
    }

    /// <summary>Repeats variants.</summary>
    [Test]
    public void RepeatsVariants()
    {
        Assert.IsTrue(BackgroundParser.TryParseRepeats("no-repeat, repeat-x", out var reps));
        Assert.AreEqual(BackgroundRepeat.NoRepeat, reps[0].X);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, reps[1].Y);
        Assert.AreEqual(BackgroundRepeat.Repeat, reps[1].X);
    }

    /// <summary>Shorthand with color.</summary>
    [Test]
    public void ShorthandWithColor()
    {
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) no-repeat center / cover #112233", Ctx(), out ImmutableArray<BackgroundLayer> layers, out Color4 color));
        Assert.AreEqual(1, layers.Length);
        // #112233 -> R=0x11, G=0x22, B=0x33
        Assert.AreEqual(0x11 / 255f, color.R, 0.001f);
        Assert.AreEqual(BackgroundSizeMode.Cover, layers[0].SizeMode);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, layers[0].RepeatX);
    }

    /// <summary>Shorthand glued slash numbers.</summary>
    [Test]
    public void ShorthandGluedSlashNumbers()
    {
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) 0 0/20px 20px no-repeat", Ctx(), out ImmutableArray<BackgroundLayer> layers, out _));
        Assert.AreEqual(0f, layers[0].PositionX.Px, 0.001f);
        Assert.AreEqual(0f, layers[0].PositionY.Px, 0.001f);
        Assert.AreEqual(20f, layers[0].SizeX.Px, 0.001f);
        Assert.AreEqual(20f, layers[0].SizeY.Px, 0.001f);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, layers[0].RepeatX);
    }

    /// <summary>Shorthand auto sizes.</summary>
    [Test]
    public void ShorthandAutoSizes()
    {
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) 0 0 / 100% auto", Ctx(), out ImmutableArray<BackgroundLayer> a, out _));
        Assert.AreEqual(100f, a[0].SizeX.Percent, 0.001f);
        Assert.AreEqual(LengthKind.Auto, a[0].SizeY.Kind);
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) 0 0 / auto 20px", Ctx(), out ImmutableArray<BackgroundLayer> b, out _));
        Assert.AreEqual(LengthKind.Auto, b[0].SizeX.Kind);
        Assert.AreEqual(20f, b[0].SizeY.Px, 0.001f);
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) 0 0 / auto", Ctx(), out ImmutableArray<BackgroundLayer> c, out _));
        Assert.AreEqual(LengthKind.Auto, c[0].SizeX.Kind);
        Assert.AreEqual(LengthKind.Auto, c[0].SizeY.Kind);
    }

    /// <summary>Shorthand two repeat keywords.</summary>
    [Test]
    public void ShorthandTwoRepeatKeywords()
    {
        Assert.IsTrue(BackgroundParser.TryParseShorthand("url(a.png) repeat no-repeat", Ctx(), out ImmutableArray<BackgroundLayer> layers, out _));
        Assert.AreEqual(BackgroundRepeat.Repeat, layers[0].RepeatX);
        Assert.AreEqual(BackgroundRepeat.NoRepeat, layers[0].RepeatY);
    }

    /// <summary>Shorthand duplicates fail.</summary>
    [Test]
    public void ShorthandDuplicatesFail()
    {
        Assert.IsFalse(BackgroundParser.TryParseShorthand("url(a.png) url(b.png)", Ctx(), out _, out _));
        Assert.IsFalse(BackgroundParser.TryParseShorthand("#fff #000", Ctx(), out _, out _));
        Assert.IsFalse(BackgroundParser.TryParseShorthand("url(a.png) repeat no-repeat repeat", Ctx(), out _, out _));
        Assert.IsFalse(BackgroundParser.TryParseShorthand("url(a.png) 0 0 / cover / contain", Ctx(), out _, out _));
    }

    /// <summary>Space round repeat fails.</summary>
    [Test]
    public void SpaceRoundRepeatFails()
    {
        Assert.IsFalse(BackgroundParser.TryParseShorthand("url(a.png) space", Ctx(), out _, out _));
        Assert.IsFalse(BackgroundParser.TryParseShorthand("url(a.png) round", Ctx(), out _, out _));
        Assert.IsFalse(BackgroundParser.TryParseRepeats("space", out _));
    }

    /// <summary>Far edge percent offsets.</summary>
    [Test]
    public void FarEdgePercentOffsets()
    {
        Assert.IsTrue(BackgroundParser.TryParsePositions("right 10% bottom 20%", Ctx(), out var pos));
        Assert.AreEqual(90f, pos[0].X.Percent, 0.001f);
        Assert.AreEqual(80f, pos[0].Y.Percent, 0.001f);
    }

    /// <summary>Box shadow required.</summary>
    [Test]
    public void BoxShadowRequired()
    {
        Assert.IsTrue(ShadowParser.TryParse("inset 0 0 0 4px #000,inset 0 12px 0 rgba(255,255,255,.22),inset 0 -16px 0 rgba(0,0,0,.35)", Ctx(), true, out ImmutableArray<Shadow> shadows));
        Assert.AreEqual(3, shadows.Length);
        Assert.IsTrue(shadows[0].Inset);
        Assert.AreEqual(4f, shadows[0].Spread, 0.001f);
        Assert.AreEqual(12f, shadows[1].OffsetY, 0.001f);
        Assert.AreEqual(-16f, shadows[2].OffsetY, 0.001f);
    }

    /// <summary>Box shadow spread defaults.</summary>
    [Test]
    public void BoxShadowSpreadDefaults()
    {
        Assert.IsTrue(ShadowParser.TryParse("3px 3px 0 #000,7px 7px 0 #000", Ctx(), true, out ImmutableArray<Shadow> shadows));
        Assert.AreEqual(2, shadows.Length);
        Assert.AreEqual(3f, shadows[0].OffsetX, 0.001f);
        Assert.AreEqual(0f, shadows[0].Spread, 0.001f);
        Assert.IsFalse(shadows[0].Inset);
    }

    /// <summary>Text shadow rules.</summary>
    [Test]
    public void TextShadowRules()
    {
        Assert.IsTrue(ShadowParser.TryParse("2px 2px 4px red", Ctx(), false, out ImmutableArray<Shadow> shadows));
        Assert.AreEqual(1f, shadows[0].Color.R, 0.001f);
        Assert.IsFalse(ShadowParser.TryParse("inset 2px 2px red", Ctx(), false, out _));
        Assert.IsFalse(ShadowParser.TryParse("2px 2px 4px 6px red", Ctx(), false, out _));
    }

    /// <summary>Shadow none empty.</summary>
    [Test]
    public void ShadowNoneEmpty()
    {
        Assert.IsTrue(ShadowParser.TryParse("none", Ctx(), true, out ImmutableArray<Shadow> shadows));
        Assert.AreEqual(0, shadows.Length);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(42);
        string alphabet = "urlinsetpcx %0123456789#.,()/no-repeatcover";
        for (int i = 0; i < 200; i++)
        {
            int len = rng.Next(0, 36);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            Assert.DoesNotThrow(() => ShadowParser.TryParse(input, Ctx(), true, out _));
            Assert.DoesNotThrow(() => BackgroundParser.TryParseShorthand(input, Ctx(), out _, out _));
            Assert.DoesNotThrow(() => BackgroundParser.TryParseImages(input, Ctx(), out _));
            Assert.DoesNotThrow(() => BackgroundParser.TryParseSizes(input, Ctx(), out _));
            Assert.DoesNotThrow(() => BackgroundParser.TryParsePositions(input, Ctx(), out _));
            Assert.DoesNotThrow(() => BackgroundParser.TryParseRepeats(input, out _));
        }
    }
}
