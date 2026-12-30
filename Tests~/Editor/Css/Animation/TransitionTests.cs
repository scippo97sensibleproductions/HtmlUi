using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Animation;

/// <summary>Smooth changes between two cascaded styles.</summary>
internal sealed class TransitionTests
{
    /// <summary>Page where .on changes opacity and width under the given transition.</summary>
    private static AnimatedPage Page(string transition, string css = ".on { opacity: 0; width: 100px }")
        => new($"#x {{ opacity: 1; width: 0; {transition} }} #x.on {{ opacity: 0; width: 100px }} {css}", "<div id=p><div id=x></div></div>");

    [Test] public void NothingMovesWhenThePageAppears()
    {
        var page = Page("transition: all 1s linear");
        Assert.IsFalse(page.IsRunning);
        Assert.AreEqual(1f, page.Style().Opacity);
    }

    [Test] public void OnlyTheNamedPropertyIsSmooth()
    {
        var page = Page("transition: opacity 2s linear");
        page["x"].ClassList.Add("on");
        page.At(10);
        Assert.AreEqual((1f, 100f), (page.Style().Opacity, page.Style().Width.Px));
        page.At(10.5);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
        page.At(12);
        Assert.AreEqual(0f, page.Style().Opacity);
        Assert.IsFalse(page.IsRunning);
        Assert.AreEqual(DirtyKind.None, page.At(13));
    }

    [Test] public void DelayHoldsTheOldValue()
    {
        var page = Page("transition: opacity 1s linear 1s");
        page["x"].ClassList.Add("on");
        page.At(0);
        page.At(0.9);
        Assert.AreEqual(1f, page.Style().Opacity);
        page.At(1.25);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void TurningBackStartsFromTheVisibleValue()
    {
        var page = Page("transition: opacity 1s linear");
        page["x"].ClassList.Add("on");
        page.At(0);
        page.At(0.5);
        page["x"].ClassList.Remove("on");
        page.At(0.5);
        Assert.AreEqual(0.5f, page.Style().Opacity, 1e-5f);
        page.At(1);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void AnotherRestyleDoesNotRestartIt()
    {
        var page = Page("transition: opacity 1s linear", ".z { color: red }");
        page["x"].ClassList.Add("on");
        page.At(0);
        page["x"].ClassList.Add("z");
        page.At(0.5);
        page.At(0.75);
        Assert.AreEqual(0.25f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void ShorthandNameCoversItsLonghands()
    {
        var page = new AnimatedPage("#x { margin: 0; transition: margin 1s linear } #x.on { margin: 10px 20px }", "<div id=x></div>");
        page["x"].ClassList.Add("on");
        page.At(0);
        page.At(0.5);
        Assert.AreEqual((5f, 10f), (page.Style().Margin.Top.Px, page.Style().Margin.Right.Px));
    }

    [Test] public void HiddenElementsJump()
    {
        var page = Page("transition: all 1s linear", ".h { display: none }");
        page["p"].ClassList.Add("h");
        page["x"].ClassList.Add("on");
        page.At(1);
        Assert.IsFalse(page.IsRunning);
        page["p"].ClassList.Remove("h");
        page.At(2);
        Assert.AreEqual(0f, page.Style().Opacity);
    }

    [Test] public void RemovingTheTransitionEndsIt()
    {
        var page = Page("transition: opacity 1s linear", "#x.n { transition: none }");
        page["x"].ClassList.Add("on");
        page.At(0);
        page["x"].ClassList.Add("n");
        page.At(0.5);
        Assert.AreEqual(0f, page.Style().Opacity);
    }
}
