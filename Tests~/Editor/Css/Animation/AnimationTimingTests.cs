using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Animation;

/// <summary>Iterations, direction, delay and fill mode.</summary>
internal sealed class AnimationTimingTests
{
    private const float None = -1f;

    private static AnimationSpec Spec(float duration = 2f, float delay = 0f, float iterations = 1f, bool alternate = false, bool reverse = false,
        bool forwards = false, bool backwards = false) => new()
    {
        Name = "a", Duration = duration, Delay = delay, Iterations = iterations, Alternate = alternate, Reverse = reverse,
        FillForwards = forwards, FillBackwards = backwards, Easing = Easing.Linear,
    };

    private static float At(AnimationSpec spec, double elapsed) => AnimationTiming.TryGetProgress(spec, elapsed, out float progress) ? progress : None;

    [TestCase(0, 0f)] [TestCase(0.5, 0.25f)] [TestCase(1.5, 0.75f)] [TestCase(2, None)] [TestCase(9, None)]
    public void OnceThenGone(double elapsed, float expected) => Assert.AreEqual(expected, At(Spec(), elapsed), 1e-6f);

    /// <summary>Progress is measured from the delay end, not from zero.</summary>
    [TestCase(0.9, None)] [TestCase(1, 0f)] [TestCase(2.5, 0.75f)] [TestCase(3, None)]
    public void DelayShiftsTheStart(double elapsed, float expected) => Assert.AreEqual(expected, At(Spec(delay: 1f), elapsed), 1e-6f);

    /// <summary>A negative delay starts the animation partway through.</summary>
    [Test] public void NegativeDelayStartsPartway() => Assert.AreEqual(0.25f, At(Spec(delay: -0.5f), 0), 1e-6f);

    [TestCase(1.99, 0.995f)] [TestCase(2, 0f)] [TestCase(5, 0.5f)] [TestCase(2000001, 0.5f)]
    public void InfiniteRepeats(double elapsed, float expected) => Assert.AreEqual(expected, At(Spec(iterations: float.PositiveInfinity), elapsed), 1e-4f);

    [TestCase(0.5, 0.25f)] [TestCase(2.5, 0.75f)] [TestCase(4.5, 0.25f)]
    public void AlternateTurnsEverySecondRun(double elapsed, float expected) => Assert.AreEqual(expected, At(Spec(iterations: 3f, alternate: true), elapsed), 1e-6f);

    /// <summary>Alternate-reverse starts at the end and walks backwards first.</summary>
    [TestCase(0.5, 0.75f)] [TestCase(2.5, 0.25f)]
    public void AlternateReverseStartsBackwards(double elapsed, float expected)
        => Assert.AreEqual(expected, At(Spec(iterations: 3f, alternate: true, reverse: true), elapsed), 1e-6f);

    /// <summary>fill-forwards holds the end value for every iteration/direction combination.</summary>
    [TestCase(1f, false, false, 1f)] [TestCase(2f, true, false, 0f)] [TestCase(3f, true, false, 1f)] [TestCase(1.5f, false, false, 0.5f)]
    [TestCase(1.5f, true, false, 0.5f)] [TestCase(1.25f, true, false, 0.75f)] [TestCase(1f, false, true, 0f)] [TestCase(0f, false, false, 0f)]
    public void ForwardsKeepsTheEnd(float iterations, bool alternate, bool reverse, float expected)
        => Assert.AreEqual(expected, At(Spec(iterations: iterations, alternate: alternate, reverse: reverse, forwards: true), 100), 1e-6f);

    [TestCase(false, 0f)] [TestCase(true, 1f)]
    public void BackwardsShowsTheStartWhileWaiting(bool reverse, float expected) => Assert.AreEqual(expected, At(Spec(delay: 1f, reverse: reverse, backwards: true), 0.5), 1e-6f);

    /// <summary>Zero duration is finished at once (visible only with fill-forwards).</summary>
    [Test] public void ZeroDurationJumpsToTheEnd()
    {
        Assert.AreEqual(None, At(Spec(duration: 0f), 0));
        Assert.AreEqual(1f, At(Spec(duration: 0f, forwards: true), 0));
        Assert.AreEqual(1f, At(Spec(duration: 0f, iterations: float.PositiveInfinity, forwards: true), 0));
    }

    /// <summary>Finished means delay + all iterations passed; infinite never finishes.</summary>
    [Test] public void FinishedOnlyAfterTheLastRun()
    {
        Assert.IsFalse(AnimationTiming.IsFinished(Spec(delay: 1f, iterations: 2f), 4.9));
        Assert.IsTrue(AnimationTiming.IsFinished(Spec(delay: 1f, iterations: 2f), 5));
        Assert.IsFalse(AnimationTiming.IsFinished(Spec(iterations: float.PositiveInfinity), 1e9));
    }
}
