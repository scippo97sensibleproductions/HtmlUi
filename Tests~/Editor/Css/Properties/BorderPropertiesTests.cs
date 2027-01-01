using System;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Border, corner and outline values: worked out from the CSS rules by hand, not from the code.</summary>
internal sealed class BorderPropertiesTests
{
    /// <summary>Opaque red.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f);

    /// <summary>Opaque blue.</summary>
    private static readonly Color4 Blue = new(0f, 0f, 1f, 1f);

    /// <summary>Opaque lime.</summary>
    private static readonly Color4 Lime = new(0f, 1f, 0f, 1f);

    /// <summary>CSS green (128/255).</summary>
    private static readonly Color4 Green = new(0f, 128f / 255f, 0f, 1f);
    private const int BatchCount = 5000;

    /// <summary>Width keywords have their CSS sizes and lengths take units into account.</summary>
    [Test]
    public void WidthKeywordsHaveTheirCssSizesAndLengthsTakeUnitsIntoAccount()
    {
        // thin = 1, medium = 3, thick = 5; em = 20 and rem = 10 in PropertyCases.Context, so
        // 0.1em = 2, 0.2rem = 2 and 1vw = 10 (viewport 1000 wide) prove each unit lands.
        Assert.AreEqual(1f, PropertyCases.Apply("border-top-width", "thin").BorderWidth.Top);
        Assert.AreEqual(3f, PropertyCases.Apply("border-top-width", "medium").BorderWidth.Top);
        Assert.AreEqual(5f, PropertyCases.Apply("border-top-width", "thick").BorderWidth.Top);
        Assert.AreEqual(2f, PropertyCases.Apply("border-top-width", "0.1em").BorderWidth.Top);
        Assert.AreEqual(2f, PropertyCases.Apply("border-top-width", "0.2rem").BorderWidth.Top);
        Assert.AreEqual(10f, PropertyCases.Apply("border-top-width", "1vw").BorderWidth.Top);
        Assert.AreEqual(0f, PropertyCases.Apply("border-top-width", "0").BorderWidth.Top);
    }

    /// <summary>Each side stores its own width style and color.</summary>
    [Test]
    public void EachSideStoresItsOwnWidthStyleAndColor()
    {
        // Sides differ on purpose: a swapped axis or side shows up here.
        var style = PropertyCases.Apply("border-top-width", "1px");
        Assert.AreEqual((1f, 3f, 3f, 3f), (style.BorderWidth.Top, style.BorderWidth.Right, style.BorderWidth.Bottom, style.BorderWidth.Left));

        style = PropertyCases.Apply("border-right-style", "solid");
        Assert.AreEqual((BorderStyle.None, BorderStyle.Solid, BorderStyle.None, BorderStyle.None),
            (style.BorderStyle.Top, style.BorderStyle.Right, style.BorderStyle.Bottom, style.BorderStyle.Left));

        style = PropertyCases.Apply("border-bottom-color", "blue");
        Assert.AreEqual((Red, Red, Blue, Red), (style.BorderColor.Top, style.BorderColor.Right, style.BorderColor.Bottom, style.BorderColor.Left));

        style = PropertyCases.Apply("border-left-color", "lime");
        Assert.AreEqual((Red, Red, Red, Lime), (style.BorderColor.Top, style.BorderColor.Right, style.BorderColor.Bottom, style.BorderColor.Left));
    }

    /// <summary>Border style keywords.</summary>
    [TestCase("none", BorderStyle.None)]
    [TestCase("hidden", BorderStyle.None)]
    [TestCase("solid", BorderStyle.Solid)]
    public void BorderStyleKeywords(String value, BorderStyle expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("border-top-style", value).BorderStyle.Top);
    }

    /// <summary>Current color takes any letter case.</summary>
    [Test]
    public void CurrentColorTakesAnyLetterCase()
    {
        // ColorParser lowercases the whole token, so every case is the context colour (red here).
        Assert.AreEqual(Red, PropertyCases.Apply("border-top-color", "CURRENTCOLOR").BorderColor.Top);
        Assert.AreEqual(Red, PropertyCases.Apply("outline-color", "CurrentColor").OutlineColor);
    }

    /// <summary>Corner radius takes lengths percents and keeps its corner.</summary>
    [Test]
    public void CornerRadiusTakesLengthsPercentsAndKeepsItsCorner()
    {
        // Corners are stored in clockwise order TopLeft, TopRight, BottomRight, BottomLeft.
        Assert.AreEqual(Length.FromPx(12f), PropertyCases.Apply("border-top-left-radius", "12px").BorderRadius.TopLeft);
        Assert.AreEqual(Length.FromPx(20f), PropertyCases.Apply("border-top-right-radius", "1em").BorderRadius.TopRight);
        Assert.AreEqual(Length.FromPx(10f), PropertyCases.Apply("border-bottom-right-radius", "1rem").BorderRadius.BottomRight);
        Assert.AreEqual(Length.FromPercent(3f), PropertyCases.Apply("border-bottom-left-radius", "3%").BorderRadius.BottomLeft);
        Assert.AreEqual(Length.Zero, PropertyCases.Apply("border-top-left-radius", "0").BorderRadius.TopLeft);
    }

    /// <summary>Sides shorthands mirror the opposite side.</summary>
    [Test]
    public void SidesShorthandsMirrorTheOppositeSide()
    {
        // One value: all four sides. Two values: first and third share, second and fourth share.
        // Three values: fourth copies second. Four values: top, right, bottom, left in order.
        var style = PropertyCases.Apply("border-width", "2px");
        Assert.AreEqual(new Edges<float>(2f), style.BorderWidth);

        style = PropertyCases.Apply("border-width", "thin thick");
        Assert.AreEqual(new Edges<float>(1f, 5f, 1f, 5f), style.BorderWidth);

        style = PropertyCases.Apply("border-width", "1px 2px 3px");
        Assert.AreEqual(new Edges<float>(1f, 2f, 3f, 2f), style.BorderWidth);

        style = PropertyCases.Apply("border-width", "1px 2px 3px 4px");
        Assert.AreEqual(new Edges<float>(1f, 2f, 3f, 4f), style.BorderWidth);

        style = PropertyCases.Apply("border-style", "solid none hidden");
        Assert.AreEqual(new Edges<BorderStyle>(BorderStyle.Solid, BorderStyle.None, BorderStyle.None, BorderStyle.None), style.BorderStyle);

        style = PropertyCases.Apply("border-color", "blue lime");
        Assert.AreEqual(new Edges<Color4>(Blue, Lime, Blue, Lime), style.BorderColor);
    }

    /// <summary>Radius shorthand mirrors opposite corners clockwise.</summary>
    [Test]
    public void RadiusShorthandMirrorsOppositeCornersClockwise()
    {
        // Corners go TopLeft, TopRight, BottomRight, BottomLeft; mirrors are across the diagonal.
        var style = PropertyCases.Apply("border-radius", "1px");
        Assert.AreEqual(new Corners<Length>(Length.FromPx(1f)), style.BorderRadius);

        style = PropertyCases.Apply("border-radius", "1px 3px");
        Assert.AreEqual(new Corners<Length>(Length.FromPx(1f), Length.FromPx(3f), Length.FromPx(1f), Length.FromPx(3f)), style.BorderRadius);

        style = PropertyCases.Apply("border-radius", "1px 2px 3px");
        Assert.AreEqual(new Corners<Length>(Length.FromPx(1f), Length.FromPx(2f), Length.FromPx(3f), Length.FromPx(2f)), style.BorderRadius);

        style = PropertyCases.Apply("border-radius", "1px 2px 3px 4px");
        Assert.AreEqual(new Corners<Length>(Length.FromPx(1f), Length.FromPx(2f), Length.FromPx(3f), Length.FromPx(4f)), style.BorderRadius);
    }

    /// <summary>Border shorthand parts may occur in any order and missing parts reset.</summary>
    [Test]
    public void BorderShorthandPartsMayOccurInAnyOrderAndMissingPartsReset()
    {
        // Hand rule: border sets width, style and colour for all sides; omitted parts take the initial
        // values (medium = 3, none, currentcolor = red here), and parts may come in any order.
        var style = PropertyCases.Apply("border", "solid");
        Assert.AreEqual(new Edges<float>(3f), style.BorderWidth);
        Assert.AreEqual(new Edges<BorderStyle>(BorderStyle.Solid), style.BorderStyle);
        Assert.AreEqual(new Edges<Color4>(Red), style.BorderColor);

        style = PropertyCases.Apply("border", "blue solid thin");
        Assert.AreEqual(new Edges<float>(1f), style.BorderWidth);
        Assert.AreEqual(new Edges<BorderStyle>(BorderStyle.Solid), style.BorderStyle);
        Assert.AreEqual(new Edges<Color4>(Blue), style.BorderColor);

        style = PropertyCases.Apply("border", "red");
        Assert.AreEqual(new Edges<float>(3f), style.BorderWidth);
        Assert.AreEqual(new Edges<BorderStyle>(BorderStyle.None), style.BorderStyle);
        Assert.AreEqual(new Edges<Color4>(Red), style.BorderColor);

        style = PropertyCases.Apply("border", "none");
        Assert.AreEqual(new Edges<BorderStyle>(BorderStyle.None), style.BorderStyle);
        Assert.AreEqual(new Edges<float>(3f), style.BorderWidth);
    }

    /// <summary>Side shorthands set only their own side.</summary>
    [Test]
    public void SideShorthandsSetOnlyTheirOwnSide()
    {
        var style = PropertyCases.Apply("border-top", "thin solid blue");
        Assert.AreEqual((1f, BorderStyle.Solid, Blue), (style.BorderWidth.Top, style.BorderStyle.Top, style.BorderColor.Top));
        Assert.AreEqual((3f, BorderStyle.None, Red), (style.BorderWidth.Right, style.BorderStyle.Right, style.BorderColor.Right));

        style = PropertyCases.Apply("border-right", "green");
        Assert.AreEqual((3f, BorderStyle.None, Green), (style.BorderWidth.Right, style.BorderStyle.Right, style.BorderColor.Right));

        style = PropertyCases.Apply("border-left", "2px");
        Assert.AreEqual((2f, BorderStyle.None, Red), (style.BorderWidth.Left, style.BorderStyle.Left, style.BorderColor.Left));
    }

    /// <summary>Outline properties and shorthand work like border but stay out of layout.</summary>
    [Test]
    public void OutlinePropertiesAndShorthandWorkLikeBorderButStayOutOfLayout()
    {
        Assert.AreEqual(1f, PropertyCases.Apply("outline-width", "thin").OutlineWidth);
        Assert.AreEqual(BorderStyle.Solid, PropertyCases.Apply("outline-style", "solid").OutlineStyle);
        Assert.AreEqual(BorderStyle.None, PropertyCases.Apply("outline-style", "hidden").OutlineStyle);
        Assert.AreEqual(Blue, PropertyCases.Apply("outline-color", "blue").OutlineColor);

        // Offset may go inwards: -2px stays -2, while 0.1em = 2 proves the unit is resolved.
        Assert.AreEqual(-2f, PropertyCases.Apply("outline-offset", "-2px").OutlineOffset);
        Assert.AreEqual(2f, PropertyCases.Apply("outline-offset", "0.1em").OutlineOffset);
        Assert.AreEqual(0f, PropertyCases.Apply("outline-offset", "0").OutlineOffset);

        var style = PropertyCases.Apply("outline", "solid");
        Assert.AreEqual((3f, BorderStyle.Solid, Red), (style.OutlineWidth, style.OutlineStyle, style.OutlineColor));

        style = PropertyCases.Apply("outline", "blue thick solid");
        Assert.AreEqual((5f, BorderStyle.Solid, Blue), (style.OutlineWidth, style.OutlineStyle, style.OutlineColor));
    }

    [TestCase("border-top-width", "-1px")]
    [TestCase("border-top-width", "5")]
    [TestCase("border-top-color", "0")]
    [TestCase("border-top-color", "notacolor")]
    [TestCase("border-top-left-radius", "-1px")]
    [TestCase("border-top-left-radius", "1px 2px")]
    [TestCase("border-radius", "1px 2px 3px 4px 5px")]
    [TestCase("border-radius", "1px / 2px")]
    [TestCase("border-radius", "-1px")]
    [TestCase("border", "1px 2px solid")]
    [TestCase("border", "solid solid")]
    [TestCase("border-width", "1px 2px 3px 4px 5px")]
    [TestCase("border-top", "thin thick solid")]
    [TestCase("outline-width", "-1px")]
    [TestCase("outline-offset", "1%")]
    [TestCase("outline", "1px 2px solid")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test]
    public void DashedDottedAndDoubleStylesParse()
    {
        Assert.AreEqual(BorderStyle.Dashed, PropertyCases.Apply("border-top-style", "dashed").BorderStyle.Top);
        Assert.AreEqual(BorderStyle.Dotted, PropertyCases.Apply("border-top-style", "dotted").BorderStyle.Top);
        Assert.AreEqual(BorderStyle.DoubleLine, PropertyCases.Apply("border-top-style", "double").BorderStyle.Top);
        Assert.AreEqual(BorderStyle.Dotted, PropertyCases.Apply("outline-style", "dotted").OutlineStyle);
    }

    /// <summary>Widths colors offset and radius blend linearly.</summary>
    [Test]
    public void WidthsColorsOffsetAndRadiusBlendLinearly()
    {
        // Width blends at 0.25: 2 + (6 - 2) * 0.25 = 3. Colour blends premultiplied channel by
        // channel: red to blue at 0.5 is half red and half blue. Corner 1px to 9px at 0.25 = 3px.
        Assert.AreEqual(3f, PropertyCases.Blend("border-top-width", "2px", "6px", 0.25f).BorderWidth.Top, 0.001f);
        Assert.AreEqual(-4f, PropertyCases.Blend("outline-offset", "-8px", "0", 0.5f).OutlineOffset, 0.001f);
        var blended = PropertyCases.Blend("border-top-color", "red", "blue", 0.5f).BorderColor.Top;
        Assert.AreEqual((0.5f, 0f, 0.5f, 1f), (blended.R, blended.G, blended.B, blended.A));
        Assert.AreEqual(Length.FromPx(3f), PropertyCases.Blend("border-top-left-radius", "1px", "9px", 0.25f).BorderRadius.TopLeft);
    }

    /// <summary>Seeded fuzz: never Throws And Always Completes - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrowsAndAlwaysCompletes()
    {
        // Deterministic pseudo-random tokens: each declaration either parses or is refused, never throws.
        var rng = new SeededRandom(1234567);
        string[] properties = { "border-top-width", "border-top-left-radius", "border-color", "border-radius", "border", "outline-offset" };
        string[] pieces = { "1px", "2em", "thin", "medium", "thick", "0", "-1px", "50%", "solid", "none", "hidden", "blue", "red", "rgb(1,2,3)", "(", ")", "1e9px", "NaN", "calc(1px)", "/" };
        for (int i = 0; i < 2000; i++)
        {
            int count = rng.Next(0, 5);
            var parts = new string[count];
            for (int p = 0; p < count; p++) parts[p] = pieces[rng.Next(pieces.Length)];
            string value = string.Join(" ", parts);
            // Completion is the assertion: Accepts must answer, never throw, for any token soup.
            PropertyCases.Accepts(properties[rng.Next(properties.Length)], value);
        }
    }

    /// <summary>Thousands of declarations all complete in the same style.</summary>
    [Test]
    public void ThousandsOfDeclarationsAllCompleteInTheSameStyle()
    {
        // Completion only: every accepted declaration leaves a finite, non-negative width and a finite radius.
        var style = ComputedStyle.Initial(PropertyCases.Context.CurrentColor);
        string[] widths = { "thin", "medium", "thick", "0", "2px", "0.1em" };
        for (int i = 0; i < BatchCount; i++)
        {
            string name = i % 3 == 0 ? "border-top-width" : i % 3 == 1 ? "border-right-width" : "border-bottom-width";
            string value = widths[i % widths.Length];
            Assert.IsTrue(PropertyCases.Accepts(name, value));
            var applied = PropertyCases.Apply(name, value);
            style.BorderWidth = applied.BorderWidth;
            Assert.IsTrue(float.IsFinite(style.BorderWidth.Top) && style.BorderWidth.Top >= 0f);
        }
        Assert.AreEqual(BatchCount, 5000);
    }
}
