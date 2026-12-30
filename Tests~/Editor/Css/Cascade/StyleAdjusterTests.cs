using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>Computed-value fix-ups that involve several properties of one element.</summary>
internal sealed class StyleAdjusterTests
{
    /// <summary>Root style carrying the given border widths/styles.</summary>
    private static ComputedStyle RootWithBorder(Edges<float> widths, Edges<BorderStyle> styles)
    {
        var style = ComputedStyle.Initial(Color4.Black);
        style.BorderWidth = widths;
        style.BorderStyle = styles;
        return style;
    }

    [Test] public void BorderSideWithoutStyleGetsZeroWidth()
    {
        var style = RootWithBorder(new Edges<float>(1f, 2f, 3f, 4f), new Edges<BorderStyle>(BorderStyle.None, BorderStyle.Solid, BorderStyle.None, BorderStyle.Solid));
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual(new Edges<float>(0f, 2f, 0f, 4f), style.BorderWidth);
    }

    [Test] public void AllBorderSidesKeepTheirWidthWhenStyled()
    {
        var style = RootWithBorder(new Edges<float>(1f, 5f, 1f, 5f), new Edges<BorderStyle>(BorderStyle.Solid));
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual(new Edges<float>(1f, 5f, 1f, 5f), style.BorderWidth);
    }

    [Test] public void OutlineWidthIsZeroWithoutOutlineStyle()
    {
        var style = ComputedStyle.Initial(Color4.Black);
        style.OutlineWidth = 9f;
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual(0f, style.OutlineWidth);
    }

    [Test] public void OutlineWidthSurvivesWithSolidStyle()
    {
        var style = ComputedStyle.Initial(Color4.Black);
        style.OutlineWidth = 9f;
        style.OutlineStyle = BorderStyle.Solid;
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual(9f, style.OutlineWidth);
    }

    /// <summary>A lone visible overflow axis becomes auto.</summary>
    [TestCase(Overflow.Visible, Overflow.Hidden, Overflow.Auto, Overflow.Hidden)]
    [TestCase(Overflow.Hidden, Overflow.Visible, Overflow.Hidden, Overflow.Auto)]
    public void LoneVisibleOverflowAxisBecomesAuto(Overflow x, Overflow y, Overflow expectedX, Overflow expectedY)
    {
        var style = ComputedStyle.Initial(Color4.Black);
        style.OverflowX = x;
        style.OverflowY = y;
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual((expectedX, expectedY), (style.OverflowX, style.OverflowY));
    }

    /// <summary>Two axes that agree stay unchanged.</summary>
    [TestCase(Overflow.Visible, Overflow.Visible)]
    [TestCase(Overflow.Auto, Overflow.Hidden)]
    [TestCase(Overflow.Scroll, Overflow.Scroll)]
    public void PairedOverflowAxesStayUnchanged(Overflow x, Overflow y)
    {
        var style = ComputedStyle.Initial(Color4.Black);
        style.OverflowX = x;
        style.OverflowY = y;
        StyleAdjuster.Apply(style, null);
        Assert.AreEqual((x, y), (style.OverflowX, style.OverflowY));
    }

    [Test] public void RootIsBlockifiedButKeepsNone()
    {
        var inline = ComputedStyle.Initial(Color4.Black);
        inline.Display = Display.Inline;
        StyleAdjuster.Apply(inline, null);
        Assert.AreEqual(Display.Block, inline.Display);

        var hidden = ComputedStyle.Initial(Color4.Black);
        hidden.Display = Display.None;
        StyleAdjuster.Apply(hidden, null);
        Assert.AreEqual(Display.None, hidden.Display);
    }

    [Test] public void ChildOfFlexContainerIsBlockified()
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.Display = Display.Flex;
        var child = ComputedStyle.Initial(Color4.Black);
        child.Display = Display.InlineBlock;
        StyleAdjuster.Apply(child, parent);
        Assert.AreEqual(Display.Block, child.Display);
    }

    [Test] public void AbsolutelyPositionedChildIsBlockified()
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.Display = Display.Block;
        var child = ComputedStyle.Initial(Color4.Black);
        child.Display = Display.InlineFlex;
        child.Position = Position.Absolute;
        StyleAdjuster.Apply(child, parent);
        Assert.AreEqual(Display.Flex, child.Display);
    }

    [Test] public void FixedChildIsBlockified()
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.Display = Display.Block;
        var child = ComputedStyle.Initial(Color4.Black);
        child.Display = Display.Inline;
        child.Position = Position.Fixed;
        StyleAdjuster.Apply(child, parent);
        Assert.AreEqual(Display.Block, child.Display);
    }

    [Test] public void PlainChildKeepsItsDisplay()
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.Display = Display.Block;
        var child = ComputedStyle.Initial(Color4.Black);
        child.Display = Display.Inline;
        StyleAdjuster.Apply(child, parent);
        Assert.AreEqual(Display.Inline, child.Display);
    }

    [Test] public void NoneStaysNoneInAFlexContainer()
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.Display = Display.Flex;
        var child = ComputedStyle.Initial(Color4.Black);
        child.Display = Display.None;
        StyleAdjuster.Apply(child, parent);
        Assert.AreEqual(Display.None, child.Display);
    }

    [Test] public void ThousandsOfAdjustmentsComplete()
    {
        for (int i = 0; i < 5000; i++)
        {
            var style = ComputedStyle.Initial(Color4.Black);
            style.BorderWidth = new Edges<float>(i % 7, i % 5, i % 11, i % 3);
            style.BorderStyle = new Edges<BorderStyle>((i & 1) == 0 ? BorderStyle.Solid : BorderStyle.None);
            StyleAdjuster.Apply(style, null);
        }
    }
}
