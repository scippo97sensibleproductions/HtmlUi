using HtmlUi.Engine;
using HtmlUi.Unity;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>Direction dominance and repeat timing for spatial navigation.</summary>
[TestFixture]
internal sealed class NavigationRepeatTests
{
    /// <summary>Dominant right wins over small up.</summary>
    [Test]
    public void DominantRightWinsOverSmallUp()
    {
        Assert.AreEqual(NavDirection.Right, NavigationRepeat.DominantDirection(0.9f, 0.6f));
    }

    /// <summary>Dominant down wins over small right.</summary>
    [Test]
    public void DominantDownWinsOverSmallRight()
    {
        Assert.AreEqual(NavDirection.Down, NavigationRepeat.DominantDirection(0.6f, -0.9f));
    }

    /// <summary>Below threshold is none.</summary>
    [Test]
    public void BelowThresholdIsNone()
    {
        Assert.IsNull(NavigationRepeat.DominantDirection(0.4f, -0.4f));
    }

    /// <summary>Exact threshold counts.</summary>
    [Test]
    public void ExactThresholdCounts()
    {
        Assert.AreEqual(NavDirection.Right, NavigationRepeat.DominantDirection(0.5f, 0f));
        Assert.AreEqual(NavDirection.Left, NavigationRepeat.DominantDirection(-0.5f, 0f));
    }

    /// <summary>Axis tie goes horizontal.</summary>
    [Test]
    public void AxisTieGoesHorizontal()
    {
        Assert.AreEqual(NavDirection.Right, NavigationRepeat.DominantDirection(0.7f, 0.7f));
        Assert.AreEqual(NavDirection.Left, NavigationRepeat.DominantDirection(-0.7f, 0.7f));
    }

    /// <summary>Negative y is down not up.</summary>
    [Test]
    public void NegativeYIsDownNotUp()
    {
        Assert.AreEqual(NavDirection.Down, NavigationRepeat.DominantDirection(0f, -1f));
        Assert.AreEqual(NavDirection.Up, NavigationRepeat.DominantDirection(0f, 1f));
    }

    /// <summary>First poll fires immediately.</summary>
    [Test]
    public void FirstPollFiresImmediately()
    {
        var repeat = new NavigationRepeat();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.016, out NavDirection dir));
        Assert.AreEqual(NavDirection.Right, dir);
    }

    /// <summary>Held direction waits for delay then repeats.</summary>
    [Test]
    public void HeldDirectionWaitsForDelayThenRepeats()
    {
        var repeat = new NavigationRepeat();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.10, out _));
        Assert.IsFalse(repeat.Poll(1f, 0f, 0.10, out _));
        Assert.IsFalse(repeat.Poll(1f, 0f, 0.10, out _));
        Assert.IsFalse(repeat.Poll(1f, 0f, 0.10, out _));
        Assert.IsFalse(repeat.Poll(1f, 0f, 0.10, out _));
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.10, out _), "0.6s of holding passes the 0.4s delay");
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.05, out _), "carried-over time reaches the 0.12s interval");
        Assert.IsFalse(repeat.Poll(1f, 0f, 0.08, out _));
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.08, out NavDirection dir));
        Assert.AreEqual(NavDirection.Right, dir);
    }

    /// <summary>Direction change fires immediately.</summary>
    [Test]
    public void DirectionChangeFiresImmediately()
    {
        var repeat = new NavigationRepeat();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.016, out _));
        Assert.IsTrue(repeat.Poll(0f, 1f, 0.016, out NavDirection dir));
        Assert.AreEqual(NavDirection.Up, dir);
    }

    /// <summary>Release stops repeat.</summary>
    [Test]
    public void ReleaseStopsRepeat()
    {
        var repeat = new NavigationRepeat();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.016, out _));
        Assert.IsFalse(repeat.Poll(0f, 0f, 0.016, out _));
        Assert.IsFalse(repeat.Poll(0f, 0f, 10.0, out _));
        Assert.IsTrue(repeat.Poll(-1f, 0f, 0.016, out NavDirection dir));
        Assert.AreEqual(NavDirection.Left, dir);
    }

    /// <summary>Reset stops repeat.</summary>
    [Test]
    public void ResetStopsRepeat()
    {
        var repeat = new NavigationRepeat();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.016, out _));
        repeat.Reset();
        Assert.IsTrue(repeat.Poll(1f, 0f, 0.016, out NavDirection dir));
        Assert.AreEqual(NavDirection.Right, dir);
    }

    /// <summary>Non finite is none.</summary>
    [Test]
    public void NonFiniteIsNone()
    {
        Assert.IsNull(NavigationRepeat.DominantDirection(float.NaN, 1f));
        Assert.IsNull(NavigationRepeat.DominantDirection(1f, float.PositiveInfinity));
        var repeat = new NavigationRepeat();
        Assert.IsFalse(repeat.Poll(float.NaN, 0f, 0.016, out _));
    }
}
