using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

internal sealed class FlexPropertiesTests
{
    /// <summary>Flex shorthand.</summary>
    [TestCase("1", 1f, 1f, 0f)]
    [TestCase("2.2 1 0", 2.2f, 1f, 0f)]
    [TestCase("3 0 40px", 3f, 0f, 40f)]
    [TestCase("40px 3 0", 3f, 0f, 40f)]
    [TestCase("40px", 1f, 1f, 40f)]
    [TestCase("2 40px", 2f, 1f, 40f)]
    public void FlexShorthand(string value, float grow, float shrink, float basis)
    {
        var style = PropertyCases.Apply("flex", value);
        Assert.AreEqual((grow, shrink, Length.FromPx(basis)), (style.FlexGrow, style.FlexShrink, style.FlexBasis));
    }

    /// <summary>Flex shorthand with automatic basis.</summary>
    [TestCase("none", 0f, 0f)]
    [TestCase("auto", 1f, 1f)]
    [TestCase("2 auto", 2f, 1f)]
    public void FlexShorthandWithAutomaticBasis(string value, float grow, float shrink)
    {
        var style = PropertyCases.Apply("flex", value);
        Assert.AreEqual((grow, shrink, Length.Auto), (style.FlexGrow, style.FlexShrink, style.FlexBasis));
    }

    [TestCase("flex", "1 40px 1")]
    [TestCase("flex", "-1")]
    [TestCase("flex", "1 1 1px 1px")]
    [TestCase("flex-flow", "row column")]
    [TestCase("flex-basis", "-1px")]
    [TestCase("order", "1.5")]
    [TestCase("align-items", "space-between")]
    [TestCase("justify-content", "baseline")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    [Test] public void FlowTakesBothPartsInAnyOrder()
    {
        var style = PropertyCases.Apply("flex-flow", "wrap column");
        Assert.AreEqual((FlexDirection.Column, FlexWrap.Wrap), (style.FlexDirection, style.FlexWrap));
    }

    [Test] public void GapGivesRowsFirst()
    {
        var style = PropertyCases.Apply("gap", "1em 5%");
        Assert.AreEqual((Length.FromPx(20f), Length.FromPercent(5f)), (style.RowGap, style.ColumnGap));
    }

    [Test] public void PlaceContentGivesTheCrossAxisFirst()
    {
        var style = PropertyCases.Apply("place-content", "center end");
        Assert.AreEqual((Align.Center, Align.End), (style.AlignContent, style.JustifyContent));
    }

    [Test] public void GrowthBlendsAndNeverTurnsNegative()
    {
        Assert.AreEqual(2.5f, PropertyCases.Blend("flex-grow", "2", "4", 0.25f).FlexGrow, 0.001f);
        Assert.AreEqual(0f, PropertyCases.Blend("flex-grow", "2", "0", 1.5f).FlexGrow);
    }
}
