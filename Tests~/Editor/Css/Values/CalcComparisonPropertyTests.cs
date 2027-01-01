using System;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Values;

/// <summary>min/max/clamp invariants over generated lengths: ordering, boundaries, and nesting (property-based, seeded).</summary>
[TestFixture]
internal sealed class CalcComparisonPropertyTests
{
    private static readonly ValueContext Context = new(16f, 16f, 800f, 600f, Color4.Black);

    private static Length Eval(string text)
    {
        Assert.That(LengthParser.TryParse(text, Context, LengthKeywords.Auto | LengthKeywords.ContentSizes, allowPercent: true, out Length value), Is.True, text);
        return value;
    }

    private static bool TryEval(string text, out Length value)
        => LengthParser.TryParse(text, Context, LengthKeywords.Auto | LengthKeywords.ContentSizes, allowPercent: true, out value);

    [Test]
    public void MinNeverExceedsArgsAndMaxNeverBelowThem()
    {
        var random = new SeededRandom(1234);
        for (int i = 0; i < 200; i++)
        {
            float a = random.Next(-50, 500), b = random.Next(-50, 500), c = random.Next(-50, 500);
            float smallest = Math.Min(a, Math.Min(b, c)), largest = Math.Max(a, Math.Max(b, c));
            Assert.That(Eval($"min({a}px, {b}px, {c}px)").Px, Is.EqualTo(smallest), $"{a},{b},{c}");
            Assert.That(Eval($"max({a}px, {b}px, {c}px)").Px, Is.EqualTo(largest), $"{a},{b},{c}");
            float clamped = Math.Clamp(b, Math.Min(a, c), Math.Max(a, c));
            // clamp(min, val, max) with min>max uses min (spec): handled by the pair below.
            Assert.That(Eval($"clamp({a}px, {b}px, {c}px)").Px, Is.EqualTo(a > c ? a : clamped), $"{a},{b},{c}");
        }
    }

    [Test]
    public void ClampBoundariesOnAndOff()
    {
        // On points: value exactly at min and at max. Off points: one px outside each.
        Assert.That(Eval("clamp(10px, 10px, 20px)").Px, Is.EqualTo(10f));
        Assert.That(Eval("clamp(10px, 9px, 20px)").Px, Is.EqualTo(10f));
        Assert.That(Eval("clamp(10px, 20px, 20px)").Px, Is.EqualTo(20f));
        Assert.That(Eval("clamp(10px, 21px, 20px)").Px, Is.EqualTo(20f));
        Assert.That(Eval("clamp(10px, 15px, 20px)").Px, Is.EqualTo(15f));
        // min > max: min wins (CSS Values 4).
        Assert.That(Eval("clamp(30px, 15px, 20px)").Px, Is.EqualTo(30f));
        Assert.That(Eval("clamp(30px, 35px, 20px)").Px, Is.EqualTo(30f));
    }

    [Test]
    public void PercentArgumentsCompareByPercent()
    {
        var result = Eval("min(50%, 20%)");
        Assert.That(result.Percent, Is.EqualTo(20f));
        Assert.That(result.Px, Is.EqualTo(0f));
        result = Eval("max(10%, 90%)");
        Assert.That(result.Percent, Is.EqualTo(90f));
    }

    [Test]
    public void MixedPxAndPercentAreRefusedWithoutABasis()
    {
        Assert.That(TryEval("min(10px, 50%)", out _), Is.False);
        Assert.That(TryEval("clamp(10px, 50%, 90%)", out _), Is.False);
        // em resolves to px through the context, so it compares fine with px.
        Assert.That(Eval("max(1em, 10px)").Px, Is.EqualTo(16f));
        Assert.That(Eval("min(1em, 10px)").Px, Is.EqualTo(10f));
    }

    [Test]
    public void NestedComparisonsAndCalcCompose()
    {
        Assert.That(Eval("min(max(10px, 30px), 20px)").Px, Is.EqualTo(20f));
        Assert.That(Eval("calc(min(50px, 20px) + 5px)").Px, Is.EqualTo(25f));
        Assert.That(Eval("calc(clamp(10px, 100px, 40px) * 2)").Px, Is.EqualTo(80f));
        Assert.That(Eval("min(10px + 5px, 3px)").Px, Is.EqualTo(3f));
    }

    [TestCase("min()")]
    [TestCase("max()")]
    [TestCase("clamp(1px, 2px)")]
    [TestCase("clamp(1px, 2px, 3px, 4px)")]
    [TestCase("min(1px,, 2px)")]
    [TestCase("min(1px 2px)")]
    [TestCase("min(1px,")]
    [TestCase("min(foo, 2px)")]
    public void MalformedComparisonsAreRefused(string text)
        => Assert.That(TryEval(text, out _), Is.False, text);

    [Test]
    public void ZeroIsAComparableLength()
    {
        Assert.That(Eval("min(0, 10px)").Px, Is.EqualTo(0f));
        Assert.That(Eval("max(0, -5px)").Px, Is.EqualTo(0f));
        Assert.That(TryEval("min(1, 10px)", out _), Is.False, "unitless nonzero is not a length");
    }

    [Test]
    public void SeededFuzzNeverThrows()
    {
        var random = new SeededRandom(99);
        string[] fragments = ["min(", "max(", "clamp(", "calc(", "10px", "50%", "0", "-3px", "1em", ",", ")", "+", "foo", " ", ""];
        for (int i = 0; i < 500; i++)
        {
            var text = new System.Text.StringBuilder();
            int parts = random.Next(1, 8);
            for (int p = 0; p < parts; p++) text.Append(fragments[random.Next(fragments.Length)]);
            Assert.DoesNotThrow(() => TryEval(text.ToString(), out _), text.ToString());
        }
    }
}
