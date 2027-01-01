using System;
using System.Text;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

internal sealed class BoxPropertiesTests
{
    /// <summary>Display keywords.</summary>
    [Test]
    public void DisplayKeywords()
    {
        Assert.AreEqual(Display.Block, PropertyCases.Apply("display", "block").Display);
        Assert.AreEqual(Display.None, PropertyCases.Apply("display", "none").Display);
        Assert.AreEqual(Display.InlineBlock, PropertyCases.Apply("display", "inline-block").Display);
        Assert.AreEqual(Display.Flex, PropertyCases.Apply("display", "flex").Display);
        Assert.AreEqual(Display.InlineFlex, PropertyCases.Apply("display", "inline-flex").Display);
        Assert.AreEqual(Display.Inline, PropertyCases.Apply("display", "inline").Display);
    }

    /// <summary>Sizes use em rem and percent.</summary>
    [Test]
    public void SizesUseEmRemAndPercent()
    {
        Assert.AreEqual(Length.FromPx(40f), PropertyCases.Apply("width", "2em").Width);
        Assert.AreEqual(Length.FromPx(30f), PropertyCases.Apply("height", "3rem").Height);
        Assert.AreEqual(Length.FromPercent(50f), PropertyCases.Apply("width", "50%").Width);
        Assert.AreEqual(Length.Auto, PropertyCases.Apply("width", "auto").Width);
        Assert.AreEqual(Length.None, PropertyCases.Apply("max-width", "none").MaxWidth);
        Assert.AreEqual(Length.FromPercent(25f), PropertyCases.Apply("max-height", "25%").MaxHeight);
    }

    /// <summary>Min content and max content are accepted.</summary>
    [Test]
    public void MinContentAndMaxContentAreAccepted()
    {
        Assert.AreEqual(LengthKind.MinContent, PropertyCases.Apply("width", "min-content").Width.Kind);
        Assert.AreEqual(LengthKind.MaxContent, PropertyCases.Apply("height", "max-content").Height.Kind);
        Assert.IsFalse(PropertyCases.Accepts("width", "min-contentx"));
    }

    /// <summary>Negative sizes are refused but margins may be negative.</summary>
    [Test]
    public void NegativeSizesAreRefusedButMarginsMayBeNegative()
    {
        Assert.IsFalse(PropertyCases.Accepts("width", "-10px"));
        Assert.IsFalse(PropertyCases.Accepts("max-width", "-1px"));
        Assert.IsFalse(PropertyCases.Accepts("padding-top", "-1px"));
        Assert.IsTrue(PropertyCases.Accepts("margin-top", "-10px"));
        Assert.AreEqual(Length.FromPx(-10f), PropertyCases.Apply("margin-top", "-10px").Margin.Top);
    }

    /// <summary>Position box sizing and overflow.</summary>
    [Test]
    public void PositionBoxSizingAndOverflow()
    {
        Assert.AreEqual(Position.Relative, PropertyCases.Apply("position", "relative").Position);
        Assert.AreEqual(Position.Absolute, PropertyCases.Apply("position", "absolute").Position);
        Assert.AreEqual(BoxSizing.BorderBox, PropertyCases.Apply("box-sizing", "border-box").BoxSizing);
        Assert.AreEqual(Overflow.Hidden, PropertyCases.Apply("overflow-x", "hidden").OverflowX);
        Assert.AreEqual(Overflow.Hidden, PropertyCases.Apply("overflow-y", "clip").OverflowY);
        Assert.AreEqual(Overflow.Auto, PropertyCases.Apply("overflow", "auto").OverflowX);
        Assert.AreEqual(Overflow.Auto, PropertyCases.Apply("overflow", "auto").OverflowY);
        var both = PropertyCases.Apply("overflow", "hidden auto");
        Assert.AreEqual((Overflow.Hidden, Overflow.Auto), (both.OverflowX, both.OverflowY));
    }

    /// <summary>Aspect ratio rules.</summary>
    [Test]
    public void AspectRatioRules()
    {
        Assert.IsNull(PropertyCases.Apply("aspect-ratio", "auto").AspectRatio);
        Assert.AreEqual(2f, PropertyCases.Apply("aspect-ratio", "2").AspectRatio!.Value, 1e-6f);
        Assert.AreEqual(16f / 9f, PropertyCases.Apply("aspect-ratio", "16 / 9").AspectRatio!.Value, 1e-5f);
        Assert.AreEqual(16f / 9f, PropertyCases.Apply("aspect-ratio", "16/9").AspectRatio!.Value, 1e-5f);
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "0"));
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "1 / 0"));
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "-1"));
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "1 / -2"));
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "1 2"));
        Assert.IsFalse(PropertyCases.Accepts("aspect-ratio", "1 / 2 / 3"));
    }

    /// <summary>Z index opacity and pointer events.</summary>
    [Test]
    public void ZIndexOpacityAndPointerEvents()
    {
        Assert.IsNull(PropertyCases.Apply("z-index", "auto").ZIndex);
        Assert.AreEqual(-3, PropertyCases.Apply("z-index", "-3").ZIndex!.Value);
        Assert.AreEqual(0.5f, PropertyCases.Apply("opacity", "0.5").Opacity, 1e-6f);
        Assert.AreEqual(0.25f, PropertyCases.Apply("opacity", "25%").Opacity, 1e-6f);
        Assert.AreEqual(1f, PropertyCases.Apply("opacity", "150%").Opacity, 1e-6f);
        Assert.AreEqual(0f, PropertyCases.Apply("opacity", "-1").Opacity, 1e-6f);
        Assert.IsFalse(PropertyCases.Apply("pointer-events", "none").PointerEvents);
        Assert.IsTrue(PropertyCases.Apply("pointer-events", "auto").PointerEvents);
    }

    /// <summary>Opacity blend clamps overshoot.</summary>
    [Test]
    public void OpacityBlendClampsOvershoot()
    {
        Assert.AreEqual(1f, PropertyCases.Blend("opacity", "0", "1", 1.5f).Opacity);
        Assert.AreEqual(0f, PropertyCases.Blend("opacity", "0", "1", -0.5f).Opacity);
        Assert.AreEqual(0.5f, PropertyCases.Blend("opacity", "0", "1", 0.5f).Opacity);
    }

    /// <summary>Content strings.</summary>
    [Test]
    public void ContentStrings()
    {
        Assert.IsNull(PropertyCases.Apply("content", "normal").Content);
        Assert.IsNull(PropertyCases.Apply("content", "none").Content);
        Assert.AreEqual("hi", PropertyCases.Apply("content", "\"hi\"").Content);
        Assert.AreEqual("", PropertyCases.Apply("content", "\"\"").Content);
        Assert.AreEqual("ab", PropertyCases.Apply("content", "\"a\" 'b'").Content);
        Assert.AreEqual("a'b", PropertyCases.Apply("content", "'a\\'b'").Content);
    }

    [TestCase("content", "attr(data-x)")]
    [TestCase("content", "counter(item)")]
    [TestCase("content", "\"a\" url(x)")]
    [TestCase("content", "open-quote")]
    [TestCase("width", "!!")]
    [TestCase("opacity", "abc")]
    [TestCase("z-index", "1.5")]
    [TestCase("display", "run-in")]
    [TestCase("position", "floating")]
    [TestCase("overflow-x", "overlay")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Margin sides mirror opposite.</summary>
    [Test]
    public void MarginSidesMirrorOpposite()
    {
        var one = PropertyCases.Apply("margin", "10px");
        Assert.AreEqual(new Edges<Length>(Length.FromPx(10f)), one.Margin);
        var two = PropertyCases.Apply("margin", "1em 5%");
        Assert.AreEqual(Length.FromPx(20f), two.Margin.Top);
        Assert.AreEqual(Length.FromPercent(5f), two.Margin.Right);
        Assert.AreEqual(Length.FromPx(20f), two.Margin.Bottom);
        Assert.AreEqual(Length.FromPercent(5f), two.Margin.Left);
        var three = PropertyCases.Apply("margin", "1px 2px 3px");
        Assert.AreEqual(new Edges<Length>(Length.FromPx(1f), Length.FromPx(2f), Length.FromPx(3f), Length.FromPx(2f)), three.Margin);
        var four = PropertyCases.Apply("margin", "1px 2px 3px 4px");
        Assert.AreEqual(new Edges<Length>(Length.FromPx(1f), Length.FromPx(2f), Length.FromPx(3f), Length.FromPx(4f)), four.Margin);
        Assert.IsFalse(PropertyCases.Accepts("margin", "1px 2px 3px 4px 5px"));
    }

    /// <summary>Padding and inset sides.</summary>
    [Test]
    public void PaddingAndInsetSides()
    {
        var padding = PropertyCases.Apply("padding", "2rem 4px");
        Assert.AreEqual(new Edges<Length>(Length.FromPx(20f), Length.FromPx(4f), Length.FromPx(20f), Length.FromPx(4f)), padding.Padding);
        var inset = PropertyCases.Apply("inset", "0 auto");
        Assert.AreEqual(new Edges<Length>(Length.Zero, Length.Auto, Length.Zero, Length.Auto), inset.Inset);
        Assert.IsFalse(PropertyCases.Accepts("padding", "-1px"));
    }

    /// <summary>Pair shorthands do not swap axes.</summary>
    [Test]
    public void PairShorthandsDoNotSwapAxes()
    {
        var marginInline = PropertyCases.Apply("margin-inline", "1px 2px");
        Assert.AreEqual(Length.FromPx(1f), marginInline.Margin.Left);
        Assert.AreEqual(Length.FromPx(2f), marginInline.Margin.Right);
        Assert.AreEqual(Length.Zero, marginInline.Margin.Top);
        var marginBlock = PropertyCases.Apply("margin-block", "3px 4px");
        Assert.AreEqual(Length.FromPx(3f), marginBlock.Margin.Top);
        Assert.AreEqual(Length.FromPx(4f), marginBlock.Margin.Bottom);
        var paddingInline = PropertyCases.Apply("padding-inline", "5px");
        Assert.AreEqual(Length.FromPx(5f), paddingInline.Padding.Left);
        Assert.AreEqual(Length.FromPx(5f), paddingInline.Padding.Right);
        var insetBlock = PropertyCases.Apply("inset-block", "6% 7%");
        Assert.AreEqual(Length.FromPercent(6f), insetBlock.Inset.Top);
        Assert.AreEqual(Length.FromPercent(7f), insetBlock.Inset.Bottom);
        var autoMargins = PropertyCases.Apply("margin-inline", "auto");
        Assert.AreEqual(Length.Auto, autoMargins.Margin.Left);
        Assert.AreEqual(Length.Auto, autoMargins.Margin.Right);
    }

    /// <summary>Insets can be negative.</summary>
    [Test]
    public void InsetsCanBeNegative()
    {
        Assert.AreEqual(Length.FromPx(-10f), PropertyCases.Apply("top", "-10px").Inset.Top);
        Assert.AreEqual(Length.Auto, PropertyCases.Apply("left", "auto").Inset.Left);
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        var random = new SeededRandom(12345);
        string[] names = ["display", "position", "box-sizing", "overflow-x", "overflow-y", "width", "height", "min-width", "max-width", "aspect-ratio", "z-index", "opacity", "pointer-events", "content", "margin", "padding", "padding-block", "inset", "margin-inline", "inset-block", "overflow"];
        const string alphabet = "abcxyz0123456789-+.eE%pxemrem/\"'(),! ";
        for (int i = 0; i < 2000; i++)
        {
            var builder = new StringBuilder();
            int length = random.Next(0, 24);
            for (int j = 0; j < length; j++) builder.Append(alphabet[random.Next(alphabet.Length)]);
            string name = names[random.Next(names.Length)];
            Assert.DoesNotThrow(() => PropertyCases.Accepts(name, builder.ToString()));
        }
    }

    /// <summary>Load thousands of declarations.</summary>
    [Test]
    public void LoadThousandsOfDeclarations()
    {
        for (int i = 0; i < 5000; i++)
        {
            var width = PropertyCases.Apply("width", $"{i % 100}px");
            Assert.AreEqual(Length.FromPx(i % 100), width.Width);
            var margin = PropertyCases.Apply("margin", $"{i % 10}px {i % 20}px");
            Assert.AreEqual(Length.FromPx(i % 10), margin.Margin.Top);
            Assert.AreEqual(Length.FromPx(i % 20), margin.Margin.Left);
        }
    }
}
