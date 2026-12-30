using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint;

/// <summary>Where a popup goes on a page of 1000 x 600.</summary>
internal sealed class PopupPlacementTests
{
    private static PageRect Place(PageRect anchor, float width, float height, float shift = 0f, float below = 0f, float above = 0f)
        => PopupPlacement.Beside(anchor, width, height, shift, below, above, 1000f, 600f);

    [Test] public void ItGoesBelowWhenItFits()
        => Assert.AreEqual(new PageRect(100, 130, 200, 300), Place(new(100, 100, 150, 30), 200, 300));

    [Test] public void ItFlipsAboveWhenThereIsMoreRoom()
        => Assert.AreEqual(new PageRect(100, 200, 200, 300), Place(new(100, 500, 150, 30), 200, 300));

    [Test] public void ItStaysBelowAndGetsLowerWhenThatSideIsLarger()
        => Assert.AreEqual(new PageRect(100, 230, 200, 370), Place(new(100, 200, 150, 30), 200, 900));

    [Test] public void ItFillsTheRoomAboveWhenItIsTooHighForBoth()
        => Assert.AreEqual(new PageRect(100, 0, 200, 400), Place(new(100, 400, 150, 30), 200, 900));

    [Test] public void MarginsAreTheGapOnTheSideItIsOn()
    {
        Assert.AreEqual(new PageRect(104, 138, 200, 300), Place(new(100, 100, 150, 30), 200, 300, shift: 4, below: 8, above: 5));
        Assert.AreEqual(new PageRect(104, 195, 200, 300), Place(new(100, 500, 150, 30), 200, 300, shift: 4, below: 8, above: 5));
    }

    [Test] public void ItNeverLeavesThePage()
    {
        Assert.AreEqual(800f, Place(new(950, 100, 40, 30), 200, 100).X);
        Assert.AreEqual(0f, Place(new(-50, 100, 40, 30), 200, 100).X);
        Assert.AreEqual(new PageRect(0, 0, 200, 100), Place(new(0, -300, 40, 30), 200, 100));
        Assert.AreEqual(new PageRect(0, 500, 200, 100), Place(new(0, 900, 40, 30), 200, 100));
    }
}
