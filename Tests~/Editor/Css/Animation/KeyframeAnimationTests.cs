using System;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Animation;

/// <summary>Keyframe animations from stylesheet text to computed style.</summary>
public sealed class KeyframeAnimationTests
{
    /// <summary>Shared test colours.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f), Blue = new(0f, 0f, 1f, 1f);

    /// <summary>Page with one #x rule plus the given keyframes.</summary>
    private static AnimatedPage Page(string rule, string keyframes, string body = "<div id=x></div>") => new($"#x {{ {rule} }} {keyframes}", body);

    /// <summary>Backslash escapes in content strings decode to their characters.</summary>
    [TestCase("'\\25B6'", "\u25B6")]
    [TestCase("'\\41 b'", "Ab")]
    [TestCase("'\\'x'", "'x")]
    public void EscapesInContentAreDecoded(string css, string text)
        => Assert.AreEqual(text, new AnimatedPage($"#x::before {{ content: {css} }}", "<div id=x></div>").Before().Content);

    [Test] public void LinearMoveBetweenTwoFrames()
    {
        var page = Page("animation: go 2s linear infinite", "@keyframes go { from { translate: 10px 100px } to { translate: 30px 0 } }");
        Assert.AreEqual(10f, page.Style().TranslateX.Px, 1e-4f);
        Assert.AreEqual(DirtyFlags.Paint, page.At(0.5));
        Assert.AreEqual(15f, page.Style().TranslateX.Px, 1e-4f);
        Assert.AreEqual(75f, page.Style().TranslateY.Px, 1e-4f);
        page.At(2.5);
        Assert.AreEqual(15f, page.Style().TranslateX.Px, 1e-4f);
    }

    [Test] public void AnimationStartsWhenThePageFirstShowsItNotAtTimeZero()
    {
        var page = Page("", ".on { animation: go 2s linear } @keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        page.At(100);
        page["x"].ClassList.Add("on");
        page.At(101);
        Assert.AreEqual(0f, page.Style().Opacity, 1e-6f);
        page.At(102);
        Assert.AreEqual(0.5f, page.Style().Opacity, 1e-5f);
        page.At(104);
        Assert.AreEqual(1f, page.Style().Opacity);
        Assert.IsFalse(page.IsRunning);
    }

    [Test] public void TheSameKeyframesCanRunTwice()
    {
        var page = Page("animation: go 1s linear, go 2s linear", "@keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        page.At(1.5);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void BlinkShowsTheElementThenTheFrame()
    {
        var page = Page("color: red; animation: blink .5s steps(1) infinite", "@keyframes blink { 50% { color: blue } }");
        Assert.AreEqual(Red, page.Style().Color);
        Assert.AreEqual(DirtyFlags.None, page.At(0.2));
        Assert.AreEqual(DirtyFlags.Paint, page.At(0.25));
        Assert.AreEqual(Blue, page.Style().Color);
        Assert.AreEqual(DirtyFlags.None, page.At(0.49));
        page.At(0.51);
        Assert.AreEqual(Red, page.Style().Color);
    }

    [Test] public void ShakeHasThreePlaces()
    {
        var page = Page("animation: shake .3s steps(1) infinite", "@keyframes shake { 33% { translate: 3px -2px } 66% { translate: -3px 2px } }");
        Assert.AreEqual(0f, page.Style().TranslateX.Px);
        page.At(0.15);
        Assert.AreEqual((3f, -2f), (page.Style().TranslateX.Px, page.Style().TranslateY.Px));
        page.At(0.25);
        Assert.AreEqual((-3f, 2f), (page.Style().TranslateX.Px, page.Style().TranslateY.Px));
    }

    [Test] public void StepsHoldStillBetweenJumps()
    {
        var page = Page("animation: trail .36s steps(3) infinite", "@keyframes trail { from { translate: -36px 0 } to { translate: -84px 0 } }");
        Assert.AreEqual(DirtyFlags.None, page.At(0.11));
        Assert.AreEqual(-36f, page.Style().TranslateX.Px, 1e-4f);
        page.At(0.13);
        Assert.AreEqual(-52f, page.Style().TranslateX.Px, 1e-4f);
        page.At(0.25);
        Assert.AreEqual(-68f, page.Style().TranslateX.Px, 1e-4f);
    }

    [Test] public void MissingFromFrameUsesTheElement()
    {
        var page = Page("background: linear-gradient(red, blue); animation: march 1s linear infinite", "@keyframes march { to { background-position: -40px 0 } }");
        page.At(0.25);
        Assert.AreEqual(-10f, page.Style().Backgrounds[0].PositionX.Px, 1e-4f);
    }

    [Test] public void FrameEasingAppliesUntilTheNextFrame()
    {
        var page = Page("animation: go 2s linear", "@keyframes go { 0% { opacity: 0; animation-timing-function: steps(1) } 50% { opacity: .5 } 100% { opacity: 1 } }");
        page.At(0.9);
        Assert.AreEqual(0f, page.Style().Opacity);
        page.At(1.5);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void WidthAnimationNeedsLayout()
    {
        var page = Page("animation: grow 1s linear", "@keyframes grow { from { width: 0 } to { width: 100px } }");
        Assert.AreEqual(DirtyFlags.Layout, page.At(0.5) & DirtyFlags.Layout);
        Assert.AreEqual(50f, page.Style().Width.Px, 1e-4f);
    }

    [Test] public void RelativeUnitsUseTheElement()
    {
        var page = Page("font-size: 20px; --d: 3em; animation: go 1s linear", "@keyframes go { from { translate: 0 0 } to { translate: var(--d) 0 } }");
        page.At(0.5);
        Assert.AreEqual(30f, page.Style().TranslateX.Px, 1e-4f);
    }

    [Test] public void ImportantDeclarationsStay()
    {
        var page = Page("opacity: .3 !important; animation: go 1s linear infinite", "@keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        page.At(0.9);
        Assert.AreEqual(0.3f, page.Style().Opacity, 1e-6f);
    }

    [Test] public void LaterAnimationWinsAndOthersKeepTheirProperties()
    {
        var page = Page("animation: a 1s linear infinite, b 1s linear infinite",
            "@keyframes a { from { opacity: 0; width: 0 } to { opacity: 0; width: 10px } } @keyframes b { from { opacity: 1 } to { opacity: 1 } }");
        page.At(0.5);
        Assert.AreEqual((1f, 5f), (page.Style().Opacity, page.Style().Width.Px));
    }

    [Test] public void RestyleDoesNotRestartARunningAnimation()
    {
        var page = Page("animation: go 2s linear infinite", ".b { color: red } @keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        page.At(1);
        page["x"].ClassList.Add("b");
        page.At(1.5);
        Assert.AreEqual(0.75f, page.Style().Opacity, 1e-5f);
        Assert.AreEqual(Red, page.Style().Color);
    }

    [Test] public void HiddenAncestorStopsAndRestarts()
    {
        var page = Page("animation: go 2s linear infinite", ".h { display: none } @keyframes go { from { opacity: 0 } to { opacity: 1 } }", "<div id=p><div id=x></div></div>");
        page.At(1);
        page["p"].ClassList.Add("h");
        page.At(1);
        Assert.IsFalse(page.IsRunning);
        page["p"].ClassList.Remove("h");
        page.At(5);
        Assert.AreEqual(0f, page.Style().Opacity, 1e-6f);
        page.At(6);
        Assert.AreEqual(0.5f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void PausedHoldsAndContinues()
    {
        var page = Page("animation: go 2s linear infinite", ".p { animation-play-state: paused !important } @keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        page.At(0.5);
        page["x"].ClassList.Add("p");
        page.At(0.5);
        page.At(9);
        Assert.AreEqual(0.25f, page.Style().Opacity, 1e-5f);
        Assert.IsFalse(page.IsRunning);
        page["x"].ClassList.Remove("p");
        page.At(9);
        page.At(9.5);
        Assert.AreEqual(0.5f, page.Style().Opacity, 1e-5f);
    }

    [Test] public void ChildrenInheritAnimatedValues()
    {
        var page = Page("animation: c 1s steps(1) infinite", "@keyframes c { from { color: red } 50% { color: blue } }", "<div id=x><b id=y>t</b></div>");
        Assert.AreEqual(Red, page.Style("y").Color);
        page.At(0.6);
        Assert.AreEqual(Blue, page.Style("y").Color);
    }

    [Test] public void PseudoElementsAnimate()
    {
        var page = new AnimatedPage("#x::before { content: 'a'; animation: go 1s linear infinite } @keyframes go { from { opacity: 0 } to { opacity: 1 } }", "<div id=x></div>");
        page.At(0.25);
        Assert.AreEqual(0.25f, page.Before().Opacity, 1e-5f);
    }

    [Test] public void StyleObjectStaysTheSame()
    {
        var page = Page("animation: go 1s linear", "@keyframes go { from { opacity: 0 } to { opacity: 1 } }");
        var before = page.Style();
        page.At(0.5);
        page.At(5);
        Assert.AreSame(before, page.Style());
    }

    [Test] public void UnknownNameIsReportedOnce()
    {
        var page = Page("animation: nope 1s infinite", "", "<div id=x></div>");
        page["x"].ClassList.Add("b");
        page.At(1);
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "CSS013"));
        Assert.AreEqual("t.css", page.Diagnostics.Items.Single(d => d.Code == "CSS013").Source);
    }

    [Test] public void SteppedPageAllocatesNothingBetweenSteps()
    {
        var page = Page("animation: s 1s steps(2) infinite", "@keyframes s { from { translate: 0 0 } to { translate: 9px 0 } }");
        long least = long.MaxValue;
        // The runtime itself allocates now and then while it optimises, so the best of a few rounds counts.
        for (int round = 0; round < 5; round++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 90; i++) page.At(0.01 + round * 0.09 + i * 0.001);
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.AreEqual(0, least);
    }

    [Test] public void OddClocksNeverThrow()
    {
        var page = Page("animation: go 1s linear infinite", "@keyframes go { from { width: 0 } to { width: 10px } }");
        foreach (double time in new[] { 5, 1, double.NaN, double.PositiveInfinity, -3, 1e18, 0 }) page.At(time);
        Assert.IsTrue(float.IsFinite(page.Style().Width.Px));
    }

    [Test] public void ALineHeightThatIsAFactorFollowsAnAnimatedFontSize()
    {
        var page = new AnimatedPage("@keyframes grow { from { font-size: 10px } to { font-size: 30px } } #x { line-height: 2; animation: grow 1s linear }", "<div id=x>a</div>");
        page.At(0.5);
        Assert.AreEqual(20f, page.Style().FontSize, 0.01f);
        Assert.AreEqual(40f, page.Style().LineHeight.Value, 0.01f);
    }
}
