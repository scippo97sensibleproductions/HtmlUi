using HtmlUi.Unity;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>Load and draw request decisions without Unity types.</summary>
[TestFixture]
internal sealed class PageLifeCycleTests
{
    /// <summary>A load is tried once for each request.</summary>
    [Test]
    public void ALoadIsTriedOnceForEachRequest()
    {
        var life = new PageLifeCycle();
        life.RequestLoad();
        Assert.IsTrue(life.IsLoadRequested);
        Assert.IsTrue(life.TakeLoad());
        Assert.IsFalse(life.IsLoadRequested);
        Assert.IsFalse(life.TakeLoad());
        life.RequestLoad();
        Assert.IsTrue(life.TakeLoad());
    }

    /// <summary>A draw request waits for a page.</summary>
    [Test]
    public void ADrawRequestWaitsForAPage()
    {
        var life = new PageLifeCycle();
        life.RequestDraw();
        Assert.IsFalse(life.TakeDraw(false, false));
        Assert.IsTrue(life.TakeDraw(true, false));
        Assert.IsFalse(life.TakeDraw(true, false));
    }

    /// <summary>A dirty page is drawn without a request.</summary>
    [Test]
    public void ADirtyPageIsDrawnWithoutARequest()
    {
        var life = new PageLifeCycle();
        Assert.IsTrue(life.TakeDraw(true, true));
        Assert.IsFalse(life.TakeDraw(true, false));
        Assert.IsFalse(life.TakeDraw(false, true));
    }

    /// <summary>A draw request survives a load.</summary>
    [Test]
    public void ADrawRequestSurvivesALoad()
    {
        var life = new PageLifeCycle();
        life.RequestDraw();
        life.RequestLoad();
        Assert.IsTrue(life.TakeLoad());
        Assert.IsTrue(life.TakeDraw(true, false));
    }
}
