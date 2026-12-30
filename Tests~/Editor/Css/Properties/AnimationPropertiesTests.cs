using System;
using System.Text;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

internal sealed class AnimationPropertiesTests
{
    private static readonly bool[] ExpectedAnimationPlayStates = new[] { true, false };
    private static readonly float[] ExpectedAnimationListsRepeatCyclically = new[] { 1f, 2f, 1f };
    private static readonly string[] ExpectedAnimationListsRepeatCyclically2 = new[] { "a", "b", "c" };
    private static readonly string[] ExpectedTransitionShorthandFullOmittedAndOrder = new[] { "opacity" };
    private static readonly string[] ExpectedTransitionShorthandFullOmittedAndOrder2 = new[] { "none" };
    /// <summary>Animation names.</summary>
    [TestCase("spin", new[] { "spin" })]
    [TestCase("none", new[] { "none" })]
    [TestCase("spin, fade, none", new[] { "spin", "fade", "none" })]
    [TestCase("\"my anim\", 'other-one'", new[] { "my anim", "other-one" })]
    [TestCase("_spin-2", new[] { "_spin-2" })]
    public void AnimationNames(string value, string[] expected)
    {
        var style = PropertyCases.Apply("animation-name", value);
        CollectionAssert.AreEqual(expected, style.AnimationLists.Names);
    }

    /// <summary>Animation durations.</summary>
    [TestCase("2s", new float[] { 2f })]
    [TestCase("200ms", new float[] { 0.2f })]
    [TestCase("1s, 500ms, 0s", new float[] { 1f, 0.5f, 0f })]
    [TestCase("0.25S", new float[] { 0.25f })]
    public void AnimationDurations(string value, float[] expected)
    {
        var style = PropertyCases.Apply("animation-duration", value);
        CollectionAssert.AreEqual(expected, style.AnimationLists.Durations);
    }

    /// <summary>Animation delays.</summary>
    [TestCase("-1s", new float[] { -1f })]
    [TestCase("0.5s, -200ms", new float[] { 0.5f, -0.2f })]
    [TestCase("250ms", new float[] { 0.25f })]
    public void AnimationDelays(string value, float[] expected)
    {
        var style = PropertyCases.Apply("animation-delay", value);
        CollectionAssert.AreEqual(expected, style.AnimationLists.Delays);
    }

    /// <summary>Animation timing functions.</summary>
    [Test]
    public void AnimationTimingFunctions()
    {
        var linear = PropertyCases.Apply("animation-timing-function", "linear");
        Assert.AreEqual(EasingKind.Linear, linear.AnimationLists.Easings[0].Kind);
        var steps = PropertyCases.Apply("animation-timing-function", "steps(3, jump-start), ease-in");
        Assert.AreEqual(2, steps.AnimationLists.Easings.Length);
        Assert.AreEqual(3, steps.AnimationLists.Easings[0].StepCount);
        Assert.IsTrue(steps.AnimationLists.Easings[0].StepStart);
        Assert.AreEqual(EasingKind.CubicBezier, steps.AnimationLists.Easings[1].Kind);
        Assert.AreEqual(0.42f, steps.AnimationLists.Easings[1].X1, 0.001f);
        var bezier = PropertyCases.Apply("animation-timing-function", "cubic-bezier(0.1, 0.2, 0.3, 0.4)");
        Assert.AreEqual((0.1f, 0.2f, 0.3f, 0.4f),
            (bezier.AnimationLists.Easings[0].X1, bezier.AnimationLists.Easings[0].Y1,
             bezier.AnimationLists.Easings[0].X2, bezier.AnimationLists.Easings[0].Y2));
    }

    /// <summary>Animation iteration counts.</summary>
    [TestCase("0", new float[] { 0f })]
    [TestCase("2.5", new float[] { 2.5f })]
    [TestCase("infinite", new float[] { float.PositiveInfinity })]
    [TestCase("1, infinite, 0", new float[] { 1f, float.PositiveInfinity, 0f })]
    public void AnimationIterationCounts(string value, float[] expected)
    {
        var style = PropertyCases.Apply("animation-iteration-count", value);
        CollectionAssert.AreEqual(expected, style.AnimationLists.Iterations);
    }

    /// <summary>Animation directions and fills.</summary>
    [Test]
    public void AnimationDirectionsAndFills()
    {
        var alt = PropertyCases.Apply("animation-direction", "alternate-reverse");
        Assert.AreEqual((true, true), alt.AnimationLists.Directions[0]);
        var rev = PropertyCases.Apply("animation-direction", "reverse, normal, alternate");
        CollectionAssert.AreEqual(new[] { (false, true), (false, false), (true, false) }, rev.AnimationLists.Directions);
        var both = PropertyCases.Apply("animation-fill-mode", "both");
        Assert.AreEqual((true, true), both.AnimationLists.FillModes[0]);
        var back = PropertyCases.Apply("animation-fill-mode", "backwards, forwards, none");
        CollectionAssert.AreEqual(new[] { (false, true), (true, false), (false, false) }, back.AnimationLists.FillModes);
    }

    /// <summary>Animation play states.</summary>
    [Test]
    public void AnimationPlayStates()
    {
        var style = PropertyCases.Apply("animation-play-state", "paused, running");
        CollectionAssert.AreEqual(ExpectedAnimationPlayStates, style.AnimationLists.Paused);
    }

    /// <summary>Animation lists repeat cyclically.</summary>
    [Test]
    public void AnimationListsRepeatCyclically()
    {
        var style = PropertyCases.Apply("animation-name", "a, b, c");
        PropertyTable.TryGet("animation-duration", out var duration);
        Assert.IsTrue(duration.TryApply(style, "1s, 2s", PropertyCases.Context));
        var specs = style.AnimationLists.ToSpecs();
        Assert.AreEqual(3, specs.Length);
        Assert.AreEqual(ExpectedAnimationListsRepeatCyclically, new[] { specs[0].Duration, specs[1].Duration, specs[2].Duration });
        Assert.AreEqual(ExpectedAnimationListsRepeatCyclically2, new[] { specs[0].Name, specs[1].Name, specs[2].Name });
        Assert.AreEqual(3, style.Animations.Length);
    }

    /// <summary>Animation none names are left out.</summary>
    [Test]
    public void AnimationNoneNamesAreLeftOut()
    {
        var style = PropertyCases.Apply("animation-name", "none, spin, none");
        var specs = style.AnimationLists.ToSpecs();
        Assert.AreEqual(1, specs.Length);
        Assert.AreEqual("spin", specs[0].Name);
        var onlyNone = PropertyCases.Apply("animation-name", "none");
        Assert.AreEqual(0, onlyNone.AnimationLists.ToSpecs().Length);
        Assert.AreEqual(0, onlyNone.Animations.Length);
    }

    /// <summary>Animation shorthand full and omitted parts.</summary>
    [Test]
    public void AnimationShorthandFullAndOmittedParts()
    {
        var full = PropertyCases.Apply("animation", "spin 2s ease-in-out 0.5s 3 alternate forwards paused");
        Assert.AreEqual(1, full.Animations.Length);
        AnimationSpec spec = full.Animations[0];
        Assert.AreEqual("spin", spec.Name);
        Assert.AreEqual(2f, spec.Duration, 0.001f);
        Assert.AreEqual(0.5f, spec.Delay, 0.001f);
        Assert.AreEqual(3f, spec.Iterations, 0.001f);
        Assert.IsTrue(spec.Alternate);
        Assert.IsFalse(spec.Reverse);
        Assert.IsTrue(spec.FillForwards);
        Assert.IsFalse(spec.FillBackwards);
        Assert.IsTrue(spec.Paused);
        Assert.AreEqual(EasingKind.CubicBezier, spec.Easing.Kind);

        var bare = PropertyCases.Apply("animation", "spin");
        Assert.AreEqual(1, bare.Animations.Length);
        Assert.AreEqual(0f, bare.Animations[0].Duration);
        Assert.AreEqual(0f, bare.Animations[0].Delay);
        Assert.AreEqual(1f, bare.Animations[0].Iterations);
        Assert.AreEqual(EasingKind.CubicBezier, bare.Animations[0].Easing.Kind);
        Assert.AreEqual(0.25f, bare.Animations[0].Easing.X1, 0.001f);

        var timesOnly = PropertyCases.Apply("animation", "fade 1s 200ms");
        Assert.AreEqual(1f, timesOnly.Animations[0].Duration, 0.001f);
        Assert.AreEqual(0.2f, timesOnly.Animations[0].Delay, 0.001f);
    }

    /// <summary>Animation shorthand order does not matter except times.</summary>
    [Test]
    public void AnimationShorthandOrderDoesNotMatterExceptTimes()
    {
        var shuffled = PropertyCases.Apply("animation", "paused reverse 3 1s both steps(2) 0.25s fade");
        AnimationSpec spec = shuffled.Animations[0];
        Assert.AreEqual("fade", spec.Name);
        Assert.AreEqual(1f, spec.Duration, 0.001f);
        Assert.AreEqual(0.25f, spec.Delay, 0.001f);
        Assert.AreEqual(3f, spec.Iterations, 0.001f);
        Assert.IsFalse(spec.Alternate);
        Assert.IsTrue(spec.Reverse);
        Assert.IsTrue(spec.FillForwards);
        Assert.IsTrue(spec.FillBackwards);
        Assert.IsTrue(spec.Paused);
        Assert.AreEqual(2, spec.Easing.StepCount);

        var swapped = PropertyCases.Apply("animation", "fade 200ms 1s");
        Assert.AreEqual(0.2f, swapped.Animations[0].Duration, 0.001f);
        Assert.AreEqual(1f, swapped.Animations[0].Delay, 0.001f);
    }

    /// <summary>Animation shorthand none and list.</summary>
    [Test]
    public void AnimationShorthandNoneAndList()
    {
        var none = PropertyCases.Apply("animation", "none");
        Assert.AreEqual(AnimationLists.Initial.Names, none.AnimationLists.Names);
        Assert.AreEqual(0, none.Animations.Length);

        var list = PropertyCases.Apply("animation", "a 1s, b 2s paused");
        Assert.AreEqual(2, list.Animations.Length);
        Assert.AreEqual("a", list.Animations[0].Name);
        Assert.AreEqual("b", list.Animations[1].Name);
        Assert.IsTrue(list.Animations[1].Paused);
        Assert.IsFalse(list.Animations[0].Paused);
    }

    /// <summary>Transition properties list.</summary>
    [TestCase("opacity", new[] { "opacity" })]
    [TestCase("all", new[] { "all" })]
    [TestCase("none", new[] { "none" })]
    [TestCase("Opacity, TRANSFORM, --custom", new[] { "opacity", "transform", "--custom" })]
    public void TransitionPropertiesList(string value, string[] expected)
    {
        var style = PropertyCases.Apply("transition-property", value);
        CollectionAssert.AreEqual(expected, style.TransitionLists.Properties);
    }

    /// <summary>Transition durations.</summary>
    [TestCase("0.3s", new float[] { 0.3f })]
    [TestCase("300ms", new float[] { 0.3f })]
    [TestCase("1s, 0s, 250ms", new float[] { 1f, 0f, 0.25f })]
    public void TransitionDurations(string value, float[] expected)
    {
        var style = PropertyCases.Apply("transition-duration", value);
        CollectionAssert.AreEqual(expected, style.TransitionLists.Durations);
    }

    /// <summary>Transition delays.</summary>
    [TestCase("-0.1s", new float[] { -0.1f })]
    [TestCase("100ms, -50ms", new float[] { 0.1f, -0.05f })]
    public void TransitionDelays(string value, float[] expected)
    {
        var style = PropertyCases.Apply("transition-delay", value);
        CollectionAssert.AreEqual(expected, style.TransitionLists.Delays);
    }

    /// <summary>Transition timing functions.</summary>
    [Test]
    public void TransitionTimingFunctions()
    {
        var style = PropertyCases.Apply("transition-timing-function", "linear, steps(4)");
        Assert.AreEqual(2, style.TransitionLists.Easings.Length);
        Assert.AreEqual(EasingKind.Linear, style.TransitionLists.Easings[0].Kind);
        Assert.AreEqual(4, style.TransitionLists.Easings[1].StepCount);
        Assert.IsFalse(style.TransitionLists.Easings[1].StepStart);
    }

    /// <summary>Transition lists repeat and filter.</summary>
    [Test]
    public void TransitionListsRepeatAndFilter()
    {
        var style = PropertyCases.Apply("transition-property", "opacity, transform, width");
        PropertyTable.TryGet("transition-duration", out var duration);
        Assert.IsTrue(duration.TryApply(style, "0.2s, 0s", PropertyCases.Context));
        var specs = style.TransitionLists.ToSpecs();
        Assert.AreEqual(2, specs.Length);
        Assert.AreEqual("opacity", specs[0].Property);
        Assert.AreEqual(0.2f, specs[0].Duration, 0.001f);
        Assert.AreEqual("width", specs[1].Property);
        Assert.AreEqual(0.2f, specs[1].Duration, 0.001f);
        Assert.AreEqual(2, style.Transitions.Length);

        var delayed = PropertyCases.Apply("transition-property", "opacity");
        PropertyTable.TryGet("transition-delay", out var delay);
        Assert.IsTrue(delay.TryApply(delayed, "-0.5s", PropertyCases.Context));
        Assert.AreEqual(0, delayed.TransitionLists.ToSpecs().Length);

        var none = PropertyCases.Apply("transition-property", "none");
        PropertyTable.TryGet("transition-duration", out var anyDuration);
        Assert.IsTrue(anyDuration.TryApply(none, "1s", PropertyCases.Context));
        Assert.AreEqual(0, none.TransitionLists.ToSpecs().Length);
    }

    /// <summary>Transition shorthand full omitted and order.</summary>
    [Test]
    public void TransitionShorthandFullOmittedAndOrder()
    {
        var full = PropertyCases.Apply("transition", "opacity 0.3s ease 0.1s");
        Assert.AreEqual(1, full.Transitions.Length);
        Assert.AreEqual("opacity", full.Transitions[0].Property);
        Assert.AreEqual(0.3f, full.Transitions[0].Duration, 0.001f);
        Assert.AreEqual(0.1f, full.Transitions[0].Delay, 0.001f);

        var shuffled = PropertyCases.Apply("transition", "linear 200ms transform");
        Assert.AreEqual("transform", shuffled.Transitions[0].Property);
        Assert.AreEqual(0.2f, shuffled.Transitions[0].Duration, 0.001f);
        Assert.AreEqual(EasingKind.Linear, shuffled.Transitions[0].Easing.Kind);

        var swappedTimes = PropertyCases.Apply("transition", "opacity 0.1s 0.3s");
        Assert.AreEqual(0.1f, swappedTimes.Transitions[0].Duration, 0.001f);
        Assert.AreEqual(0.3f, swappedTimes.Transitions[0].Delay, 0.001f);

        var bare = PropertyCases.Apply("transition", "opacity");
        CollectionAssert.AreEqual(ExpectedTransitionShorthandFullOmittedAndOrder, bare.TransitionLists.Properties);
        Assert.AreEqual(0, bare.Transitions.Length);

        var none = PropertyCases.Apply("transition", "none");
        CollectionAssert.AreEqual(ExpectedTransitionShorthandFullOmittedAndOrder2, none.TransitionLists.Properties);
        Assert.AreEqual(0, none.Transitions.Length);

        var list = PropertyCases.Apply("transition", "opacity .3s ease .1s, transform 200ms linear");
        Assert.AreEqual(2, list.Transitions.Length);
        Assert.AreEqual("transform", list.Transitions[1].Property);
        Assert.AreEqual(0.2f, list.Transitions[1].Duration, 0.001f);
    }

    [TestCase("animation-duration", "-1s")]
    [TestCase("animation-duration", "1")]
    [TestCase("animation-duration", "1px")]
    [TestCase("animation-iteration-count", "-1")]
    [TestCase("animation-iteration-count", "1s")]
    [TestCase("animation-direction", "sideways")]
    [TestCase("animation-direction", "normal, reverse, bogus")]
    [TestCase("animation-fill-mode", "forward")]
    [TestCase("animation-play-state", "stopped")]
    [TestCase("animation-name", "1spin")]
    [TestCase("animation-name", "spin,")]
    [TestCase("animation-timing-function", "cubic-bezier(2, 0, 0, 1)")]
    [TestCase("animation-timing-function", "steps(0)")]
    [TestCase("animation", "spin -1s")]
    [TestCase("animation", "spin 1s 2s 3s")]
    [TestCase("animation", "spin spin 1s")]
    [TestCase("animation", "1s")]
    [TestCase("transition-duration", "-0.3s")]
    [TestCase("transition-duration", "0.3")]
    [TestCase("transition-property", "1opacity")]
    [TestCase("transition-property", "\"opacity\"")]
    [TestCase("transition-timing-function", "ease, bogus")]
    [TestCase("transition", "opacity -1s")]
    [TestCase("transition", "opacity 1s 2s 3s")]
    [TestCase("animation-delay", "soon")]
    [TestCase("transition-delay", "1em")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>Huge and odd values stay finite.</summary>
    [Test]
    public void HugeAndOddValuesStayFinite()
    {
        var huge = PropertyCases.Apply("animation-duration", "1e9s");
        Assert.AreEqual(1e9f, huge.AnimationLists.Durations[0], 1f);
        var hugeCount = PropertyCases.Apply("animation-iteration-count", "1e9");
        Assert.AreEqual(1e9f, hugeCount.AnimationLists.Iterations[0], 1f);
        Assert.IsFalse(PropertyCases.Accepts("animation-duration", "1e999s"));
        Assert.IsFalse(PropertyCases.Accepts("animation-iteration-count", "nan"));
        Assert.IsFalse(PropertyCases.Accepts("animation-iteration-count", "inf"));
        Assert.IsFalse(PropertyCases.Accepts("animation-delay", "1e999s"));
        Assert.IsFalse(PropertyCases.Accepts("transition-duration", "1e999ms"));
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void FuzzNeverThrows()
    {
        var rng = new SeededRandom(20261223);
        string[] names = ["animation-name", "animation-duration", "animation-delay", "animation-timing-function",
            "animation-iteration-count", "animation-direction", "animation-fill-mode", "animation-play-state",
            "animation", "transition-property", "transition-duration", "transition-delay",
            "transition-timing-function", "transition"];
        string alphabet = "abcspinfeartl01.,s():ms-\"'∞eE+ ";
        var builder = new StringBuilder();
        for (int i = 0; i < 400; i++)
        {
            builder.Clear();
            int length = rng.Next(0, 40);
            for (int j = 0; j < length; j++) builder.Append(alphabet[rng.Next(alphabet.Length)]);
            string input = builder.ToString();
            string name = names[rng.Next(names.Length)];
            Assert.DoesNotThrow(() => PropertyCases.Accepts(name, input));
        }
    }

    /// <summary>Load completes.</summary>
    [Test]
    public void LoadCompletes()
    {
        var names = new StringBuilder();
        var durations = new StringBuilder();
        for (int i = 0; i < 5000; i++)
        {
            if (i > 0) { names.Append(", "); durations.Append(", "); }
            names.Append("anim").Append(i);
            durations.Append(i % 3).Append('s');
        }
        var style = PropertyCases.Apply("animation-name", names.ToString());
        PropertyTable.TryGet("animation-duration", out var duration);
        Assert.IsTrue(duration.TryApply(style, durations.ToString(), PropertyCases.Context));
        Assert.AreEqual(5000, style.AnimationLists.ToSpecs().Length);

        var transitionNames = new StringBuilder();
        for (int i = 0; i < 5000; i++)
        {
            if (i > 0) transitionNames.Append(", ");
            transitionNames.Append("prop").Append(i);
        }
        var transitionStyle = PropertyCases.Apply("transition-property", transitionNames.ToString());
        PropertyTable.TryGet("transition-duration", out var transitionDuration);
        Assert.IsTrue(transitionDuration.TryApply(transitionStyle, "1s", PropertyCases.Context));
        Assert.AreEqual(5000, transitionStyle.TransitionLists.ToSpecs().Length);
    }
}
