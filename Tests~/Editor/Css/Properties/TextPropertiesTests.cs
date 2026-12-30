using System;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

internal sealed class TextPropertiesTests
{
    private static readonly string[] ExpectedFamilyListIsSplitAndUnquoted = new[] { "Segoe UI", "Arial", "sans-serif" };
    private static readonly string[] ExpectedFontShorthandSetsEveryPart = new[] { "Arial", "sans-serif" };
    private static readonly string[] ExpectedFontShorthandOmitsOptionalParts = new[] { "Georgia", "serif" };
    /// <summary>Font size variants.</summary>
    [TestCase("9px", 9f)]
    [TestCase("0", 0f)]
    [TestCase("xx-small", 9f)]
    [TestCase("x-small", 10f)]
    [TestCase("small", 13f)]
    [TestCase("medium", 16f)]
    [TestCase("large", 18f)]
    [TestCase("x-large", 24f)]
    [TestCase("xx-large", 32f)]
    [TestCase("1em", 20f)]
    [TestCase("2rem", 20f)]
    [TestCase("3vw", 30f)]
    [TestCase("150%", 30f)]
    [TestCase("50%", 10f)]
    public void FontSizeVariants(string value, float expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("font-size", value).FontSize, 0.001f);
    }

    [Test] public void FontSizeRelativeKeywordsUseTheParentSize()
    {
        Assert.AreEqual(20f / 1.2f, PropertyCases.Apply("font-size", "smaller").FontSize, 0.001f);
        Assert.AreEqual(24f, PropertyCases.Apply("font-size", "larger").FontSize, 0.001f);
    }

    [TestCase("font-size", "-1px")]
    [TestCase("font-size", "-5%")]
    [TestCase("font-size", "12")]
    [TestCase("font-size", "huge")]
    public void FontSizeRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void ColorParsesNamedAndRgb()
    {
        Assert.AreEqual(Color4.Black, PropertyCases.Apply("color", "black").Color);
        Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), PropertyCases.Apply("color", "red").Color);
        Assert.AreEqual(new Color4(0f, 1f, 0f, 1f), PropertyCases.Apply("color", "rgb(0, 255, 0)").Color);
        Assert.AreEqual(Color4.White, PropertyCases.Apply("color", "rgb(255 255 255)").Color);
    }

    [Test] public void ColorCurrentColorUsesTheContextColour()
    {
        Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), PropertyCases.Apply("color", "currentColor").Color);
    }

    [TestCase("color", "notacolour")]
    [TestCase("color", "#12")]
    [TestCase("color", "rgb()")]
    public void ColorRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void ColourBlendsPremultiplied()
    {
        var mid = PropertyCases.Blend("color", "rgba(255, 0, 0, 1)", "rgba(0, 255, 0, 0)", 0.5f);
        Assert.AreEqual(new Color4(1f, 0f, 0f, 0.5f), mid.Color);
    }

    [Test] public void FamilyListIsSplitAndUnquoted()
    {
        var families = PropertyCases.Apply("font-family", "\"Segoe UI\", Arial, sans-serif").FontFamily;
        Assert.AreEqual(ExpectedFamilyListIsSplitAndUnquoted, families);
    }

    [TestCase("font-family", "\"Open Sans\", Helvetica")]
    public void FamilyAcceptsQuotedNames(string name, string value) => Assert.IsTrue(PropertyCases.Accepts(name, value));

    [TestCase("font-family", "")]
    [TestCase("font-family", ", ,")]
    [TestCase("font-family", "!!")]
    public void FamilyRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Font weight variants.</summary>
    [TestCase("normal", 400)]
    [TestCase("bold", 700)]
    [TestCase("1", 1)]
    [TestCase("1000", 1000)]
    [TestCase("650", 650)]
    public void FontWeightVariants(string value, int expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("font-weight", value).FontWeight);
    }

    [TestCase("font-weight", "bolder")]
    [TestCase("font-weight", "lighter")]
    [TestCase("font-weight", "0")]
    [TestCase("font-weight", "1001")]
    [TestCase("font-weight", "1.5")]
    [TestCase("font-weight", "heavy")]
    public void FontWeightRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void FontWeightBlendsByRounding()
    {
        Assert.AreEqual(600, PropertyCases.Blend("font-weight", "400", "800", 0.5f).FontWeight);
        Assert.AreEqual(500, PropertyCases.Blend("font-weight", "400", "800", 0.25f).FontWeight);
    }

    /// <summary>Font style variants.</summary>
    [TestCase("normal", false)]
    [TestCase("italic", true)]
    [TestCase("oblique", true)]
    public void FontStyleVariants(string value, bool expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("font-style", value).Italic);
    }

    [TestCase("font-style", "oblique 10deg")]
    [TestCase("font-style", "slanted")]
    public void FontStyleRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void LineHeightNormalAndFactor()
    {
        Assert.IsNull(PropertyCases.Apply("line-height", "normal").LineHeight);
        var style = PropertyCases.Apply("line-height", "1.5");
        Assert.IsNotNull(style.LineHeight);
        Assert.AreEqual(24f, style.LineHeight.Value, 0.001f);
    }

    [Test] public void LineHeightFactorFollowsItsOwnFontSize()
    {
        var style = PropertyCases.Apply("line-height", "2");
        Assert.AreEqual(32f, style.LineHeight.Value, 0.001f);
        style.FontSize = 20f;
        Assert.AreEqual(40f, style.LineHeight.Value, 0.001f);
    }

    /// <summary>Line height lengths.</summary>
    [TestCase("150%", 30f)]
    [TestCase("1.5em", 30f)]
    [TestCase("28px", 28f)]
    [TestCase("2rem", 20f)]
    [TestCase("0", 0f)]
    public void LineHeightLengths(string value, float expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("line-height", value).LineHeight.Value, 0.001f);
    }

    [TestCase("line-height", "-1")]
    [TestCase("line-height", "-10px")]
    [TestCase("line-height", "-5%")]
    public void LineHeightRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Letter spacing variants.</summary>
    [TestCase("normal", 0f)]
    [TestCase("2px", 2f)]
    [TestCase("-1px", -1f)]
    [TestCase("0.5em", 10f)]
    [TestCase("1rem", 10f)]
    public void LetterSpacingVariants(string value, float expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("letter-spacing", value).LetterSpacing, 0.001f);
    }

    /// <summary>Word spacing variants.</summary>
    [TestCase("normal", 0f)]
    [TestCase("4px", 4f)]
    [TestCase("-2px", -2f)]
    [TestCase("0.25em", 5f)]
    public void WordSpacingVariants(string value, float expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("word-spacing", value).WordSpacing, 0.001f);
    }

    [TestCase("letter-spacing", "wide")]
    [TestCase("letter-spacing", "5%")]
    [TestCase("word-spacing", "5%")]
    public void SpacingRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Text align variants.</summary>
    [TestCase("left", TextAlign.Left)]
    [TestCase("right", TextAlign.Right)]
    [TestCase("center", TextAlign.Center)]
    [TestCase("justify", TextAlign.Justify)]
    [TestCase("start", TextAlign.Left)]
    [TestCase("end", TextAlign.Right)]
    public void TextAlignVariants(string value, TextAlign expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("text-align", value).TextAlign);
    }

    /// <summary>White space variants.</summary>
    [TestCase("normal", WhiteSpace.Normal)]
    [TestCase("nowrap", WhiteSpace.NoWrap)]
    [TestCase("pre", WhiteSpace.Pre)]
    [TestCase("pre-wrap", WhiteSpace.PreWrap)]
    [TestCase("pre-line", WhiteSpace.PreLine)]
    public void WhiteSpaceVariants(string value, WhiteSpace expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("white-space", value).WhiteSpace);
    }

    /// <summary>Text transform variants.</summary>
    [TestCase("none", TextTransform.None)]
    [TestCase("uppercase", TextTransform.Uppercase)]
    [TestCase("lowercase", TextTransform.Lowercase)]
    [TestCase("capitalize", TextTransform.Capitalize)]
    public void TextTransformVariants(string value, TextTransform expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("text-transform", value).TextTransform);
    }

    /// <summary>Text overflow variants.</summary>
    [TestCase("clip", TextOverflow.Clip)]
    [TestCase("ellipsis", TextOverflow.Ellipsis)]
    public void TextOverflowVariants(string value, TextOverflow expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("text-overflow", value).TextOverflow);
    }

    /// <summary>Vertical align variants.</summary>
    [TestCase("baseline", VerticalAlign.Baseline)]
    [TestCase("top", VerticalAlign.Top)]
    [TestCase("middle", VerticalAlign.Middle)]
    [TestCase("bottom", VerticalAlign.Bottom)]
    public void VerticalAlignVariants(string value, VerticalAlign expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("vertical-align", value).VerticalAlign);
    }

    /// <summary>Visibility variants.</summary>
    [TestCase("visible", Visibility.Visible)]
    [TestCase("hidden", Visibility.Hidden)]
    public void VisibilityVariants(string value, Visibility expected)
    {
        Assert.AreEqual(expected, PropertyCases.Apply("visibility", value).Visibility);
    }

    [TestCase("text-align", "middle")]
    [TestCase("white-space", "wrap")]
    [TestCase("text-transform", "titlecase")]
    [TestCase("text-overflow", "fade")]
    [TestCase("vertical-align", "center")]
    [TestCase("visibility", "collapse")]
    public void KeywordPropertiesRefuseUnknownWords(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void TextShadowNoneIsEmpty()
    {
        Assert.AreEqual(0, PropertyCases.Apply("text-shadow", "none").TextShadows.Length);
    }

    [Test] public void TextShadowOffsetsBlurAndColour()
    {
        var shadow = PropertyCases.Apply("text-shadow", "1px 2px 3px red").TextShadows[0];
        Assert.AreEqual((1f, 2f, 3f, 0f, new Color4(1f, 0f, 0f, 1f), false),
            (shadow.OffsetX, shadow.OffsetY, shadow.Blur, shadow.Spread, shadow.Color, shadow.Inset));
    }

    [Test] public void TextShadowAsymmetricOffsetsKeepTheirAxes()
    {
        var shadow = PropertyCases.Apply("text-shadow", "12px -4px 0 blue").TextShadows[0];
        Assert.AreEqual(12f, shadow.OffsetX);
        Assert.AreEqual(-4f, shadow.OffsetY);
    }

    [Test] public void TextShadowColourMayComeFirstAndDefaultsToCurrentColour()
    {
        var first = PropertyCases.Apply("text-shadow", "red 1px 1px").TextShadows[0];
        Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), first.Color);
        var plain = PropertyCases.Apply("text-shadow", "1px 1px").TextShadows[0];
        Assert.AreEqual(new Color4(1f, 0f, 0f, 1f), plain.Color);
    }

    [Test] public void TextShadowListKeepsOrder()
    {
        var shadows = PropertyCases.Apply("text-shadow", "1px 2px red, -3px 4px 5px blue").TextShadows;
        Assert.AreEqual(2, shadows.Length);
        Assert.AreEqual((1f, 2f), (shadows[0].OffsetX, shadows[0].OffsetY));
        Assert.AreEqual((-3f, 4f, 5f), (shadows[1].OffsetX, shadows[1].OffsetY, shadows[1].Blur));
    }

    [TestCase("text-shadow", "inset 1px 1px")]
    [TestCase("text-shadow", "1px")]
    [TestCase("text-shadow", "1px 1px -1px")]
    [TestCase("text-shadow", "1px 1px 1px 1px")]
    public void TextShadowRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void CursorKeywords()
    {
        Assert.IsNull(PropertyCases.Apply("cursor", "auto").Cursor);
        Assert.AreEqual("pointer", PropertyCases.Apply("cursor", "pointer").Cursor);
        Assert.AreEqual("crosshair", PropertyCases.Apply("cursor", "crosshair").Cursor);
        Assert.AreEqual("wait", PropertyCases.Apply("cursor", "wait").Cursor);
    }

    [TestCase("cursor", "url(x.png)")]
    [TestCase("cursor", "12px")]
    [TestCase("cursor", "pointer !")]
    public void CursorRefusesNonKeywords(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Decoration line variants.</summary>
    [TestCase("none", false, false)]
    [TestCase("underline", true, false)]
    [TestCase("line-through", false, true)]
    [TestCase("underline line-through", true, true)]
    [TestCase("line-through underline", true, true)]
    public void DecorationLineVariants(string value, bool underline, bool lineThrough)
    {
        var style = PropertyCases.Apply("text-decoration-line", value);
        Assert.AreEqual((underline, lineThrough), (style.Underline, style.LineThrough));
    }

    [TestCase("text-decoration-line", "overline")]
    [TestCase("text-decoration-line", "underline underline")]
    [TestCase("text-decoration-line", "none underline")]
    [TestCase("text-decoration-line", "solid")]
    public void DecorationLineRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void FontShorthandSetsEveryPart()
    {
        var style = PropertyCases.Apply("font", "italic bold 16px/1.5 Arial, sans-serif");
        Assert.AreEqual(16f, style.FontSize);
        Assert.AreEqual(700, style.FontWeight);
        Assert.IsTrue(style.Italic);
        Assert.AreEqual(24f, style.LineHeight.Value);
        Assert.AreEqual(ExpectedFontShorthandSetsEveryPart, style.FontFamily);
    }

    [Test] public void FontShorthandOmitsOptionalParts()
    {
        var plain = PropertyCases.Apply("font", "20px Georgia, serif");
        Assert.AreEqual((20f, 400, false), (plain.FontSize, plain.FontWeight, plain.Italic));
        Assert.IsNull(plain.LineHeight);
        Assert.AreEqual(ExpectedFontShorthandOmitsOptionalParts, plain.FontFamily);

        var weightOnly = PropertyCases.Apply("font", "700 18px Arial");
        Assert.AreEqual((18f, 700, false), (weightOnly.FontSize, weightOnly.FontWeight, weightOnly.Italic));

        var styleOnly = PropertyCases.Apply("font", "oblique 14px Arial");
        Assert.AreEqual((14f, 400, true), (styleOnly.FontSize, styleOnly.FontWeight, styleOnly.Italic));
    }

    [Test] public void FontShorthandPartOrderWithinThePrefixDoesNotMatter()
    {
        var a = PropertyCases.Apply("font", "italic 700 16px Arial");
        var b = PropertyCases.Apply("font", "700 italic 16px Arial");
        Assert.AreEqual((700, true), (a.FontWeight, a.Italic));
        Assert.AreEqual((700, true), (b.FontWeight, b.Italic));
    }

    [Test] public void FontShorthandLineHeightIsRelativeToItsOwnSize()
    {
        var style = PropertyCases.Apply("font", "20px/150% Arial");
        Assert.AreEqual(30f, style.LineHeight.Value);
        var emStyle = PropertyCases.Apply("font", "20px/1.5em Arial");
        Assert.AreEqual(30f, emStyle.LineHeight.Value);
        var pxStyle = PropertyCases.Apply("font", "20px/28px Arial");
        Assert.AreEqual(28f, pxStyle.LineHeight.Value);
        var factorStyle = PropertyCases.Apply("font", "20px/1.5 Arial");
        Assert.AreEqual(1.5f, factorStyle.SpecifiedLineHeight.Factor.Value);
        Assert.AreEqual(30f, factorStyle.LineHeight.Value);
    }

    [Test] public void FontShorthandSizeUsesKeywordsAndRelativeUnits()
    {
        Assert.AreEqual(32f, PropertyCases.Apply("font", "xx-large Arial").FontSize);
        Assert.AreEqual(20f, PropertyCases.Apply("font", "1em Arial").FontSize);
        Assert.AreEqual(10f, PropertyCases.Apply("font", "50% Arial").FontSize);
    }

    [TestCase("font", "Arial")]
    [TestCase("font", "16px")]
    [TestCase("font", "bold Arial")]
    [TestCase("font", "16px/ Arial")]
    [TestCase("font", "9000 16px Arial")]
    [TestCase("font", "obliquee 16px Arial")]
    [TestCase("font", "bolder 16px Arial")]
    [TestCase("font", "16px -2 Arial")]
    public void FontShorthandRefusesBadValues(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Text decoration shorthand variants.</summary>
    [TestCase("none", false, false)]
    [TestCase("underline", true, false)]
    [TestCase("underline solid", true, false)]
    [TestCase("line-through currentcolor", false, true)]
    [TestCase("underline line-through solid currentcolor", true, true)]
    [TestCase("solid", false, false)]
    public void TextDecorationShorthandVariants(string value, bool underline, bool lineThrough)
    {
        var style = PropertyCases.Apply("text-decoration", value);
        Assert.AreEqual((underline, lineThrough), (style.Underline, style.LineThrough));
    }

    [TestCase("text-decoration", "underline wavy")]
    [TestCase("text-decoration", "underline red")]
    [TestCase("text-decoration", "underline dotted")]
    [TestCase("text-decoration", "overline")]
    [TestCase("text-decoration", "underline solid solid")]
    public void TextDecorationShorthandRefusesUnsupportedParts(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void SpacingBlends()
    {
        Assert.AreEqual(2f, PropertyCases.Blend("letter-spacing", "0px", "4px", 0.5f).LetterSpacing, 0.001f);
        Assert.AreEqual(4f, PropertyCases.Blend("word-spacing", "0px", "8px", 0.5f).WordSpacing, 0.001f);
    }

    [Test] public void OversizedValuesStayFinite()
    {
        Assert.AreEqual(1e9f, PropertyCases.Apply("line-height", "1e9").SpecifiedLineHeight.Factor!.Value);
        Assert.AreEqual(new LineHeight(1e9f, null), PropertyCases.Apply("line-height", "1e9px").SpecifiedLineHeight);
        Assert.AreEqual(100000f, PropertyCases.Apply("font-size", "1e9px").FontSize);
        Assert.AreEqual(1e9f, PropertyCases.Apply("letter-spacing", "1e9px").LetterSpacing);
        Assert.IsFalse(PropertyCases.Accepts("font-size", "calc(1e9px * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9 * 1e9)"));
    }

    [Test] public void SeededFuzzNeverThrows()
    {
        var rng = new SeededRandom(12345);
        string[] names = { "font-size", "color", "font-family", "font-weight", "font-style", "line-height", "letter-spacing", "word-spacing", "text-align", "white-space", "text-transform", "text-shadow", "visibility", "cursor", "text-overflow", "vertical-align", "text-decoration-line", "font", "text-decoration" };
        string alphabet = "abcXYZ0123456789 -_,/%\"'()pxemrgb#!.";
        for (int i = 0; i < 600; i++)
        {
            int len = rng.Next(0, 40);
            var chars = new char[len];
            for (int j = 0; j < len; j++) chars[j] = alphabet[rng.Next(alphabet.Length)];
            string input = new string(chars);
            string name = names[rng.Next(names.Length)];
            Assert.DoesNotThrow(() => PropertyCases.Accepts(name, input));
        }
    }

    [Test] public void ThousandsOfDeclarationsComplete()
    {
        for (int i = 0; i < 5000; i++)
        {
            string size = (i % 50) + "px";
            var style = PropertyCases.Apply("font-size", size);
            Assert.AreEqual((float)(i % 50), style.FontSize);
            Assert.IsTrue(PropertyCases.Accepts("letter-spacing", i + "px"));
            Assert.IsTrue(PropertyCases.Accepts("line-height", "1.25"));
        }
    }
}
