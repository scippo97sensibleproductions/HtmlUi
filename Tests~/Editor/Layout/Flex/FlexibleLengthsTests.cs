using HtmlUi.Css;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Flex;

/// <summary>Flexible lengths per CSS Flexible Box Layout 9.7, with hand-computed expectations.</summary>
[TestFixture]
internal class FlexibleLengthsTests
{
    private const float Tol = 0.01f;

    private static FlexItem Item(float grow, float shrink, float baseSize, float min = 0f, float max = BoxSizer.MaxSize,
        float margins = 0f, float edges = 0f, float marginEnd = 0f)
    {
        FlexItem item = new(new LayoutBox { Style = new ComputedStyle() })
        {
            Grow = grow,
            Shrink = shrink,
            Base = baseSize,
            Min = min,
            Max = max,
            MainEdges = edges,
        };
        item.MainMargins = new FlexMargins(margins, marginEnd);
        return item;
    }

    /// <summary>Check.</summary>
    private static void Check(List<FlexItem> items, params float[] expected)
    {
        Assert.AreEqual(expected.Length, items.Count);
        for (int i = 0; i < expected.Length; i++)
            Assert.AreEqual(expected[i], items[i].Main, Tol, $"item {i}");
    }

    /// <summary>Weighted grow fills line with gaps.</summary>
    [Test]
    public void WeightedGrowFillsLineWithGaps()
    {
        // Gaps take 3*30 = 90, free = 1776 - 90 = 1686. Factor sum 2.2+1.2+1.2+0.6 = 5.20.
        // Shares: 1686*2.2/5.2 = 713.307..., 1686*1.2/5.2 = 389.076..., 389.076..., 1686*0.6/5.2 = 194.538...
        var items = new List<FlexItem>
        {
            Item(2.2f, 0f, 0f),
            Item(1.2f, 0f, 0f),
            Item(1.2f, 0f, 0f),
            Item(0.6f, 0f, 0f),
        };
        FlexibleLengths.Resolve(items, 1776f, 30f);
        Check(items, 713.31f, 389.08f, 389.08f, 194.54f);
        float total = 0f;
        foreach (var item in items) total += item.Main;
        Assert.AreEqual(1776f - 90f, total, Tol);
    }

    /// <summary>Equal growth from different bases.</summary>
    [Test]
    public void EqualGrowthFromDifferentBases()
    {
        // free = 300 - 140 = 160, each grow 1 of sum 2 gets +80: 20+80 = 100, 120+80 = 200.
        var items = new List<FlexItem> { Item(1f, 0f, 20f), Item(1f, 0f, 120f) };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 100f, 200f);
    }

    /// <summary>Factor sum below one fills half the free space.</summary>
    [Test]
    public void FactorSumBelowOneFillsHalfTheFreeSpace()
    {
        // Hypothetical sum 0 < 200, so growing. factorSum = 0.5 < 1 and |200*0.5| = 100 < |200|,
        // so free becomes initialFree * 0.5 = 100. Each gets 100 * 0.25 / 0.5 = 50. Total 100, half the line.
        var items = new List<FlexItem> { Item(0.25f, 0f, 0f), Item(0.25f, 0f, 0f) };
        FlexibleLengths.Resolve(items, 200f, 0f);
        Check(items, 50f, 50f);
    }

    /// <summary>One max leaves the rest to share.</summary>
    [Test]
    public void OneMaxLeavesTheRestToShare()
    {
        // Round 1: free = 400, each gets 400/3 = 133.33. Item 0 clamps to max 50, violation -83.33.
        // Item 0 freezes at 50. Round 2: free = 400 - 50 = 350, items 1 and 2 get 175 each (base 0).
        var items = new List<FlexItem>
        {
            Item(1f, 0f, 0f, max: 50f),
            Item(1f, 0f, 0f),
            Item(1f, 0f, 0f),
        };
        FlexibleLengths.Resolve(items, 400f, 0f);
        Check(items, 50f, 175f, 175f);
    }

    /// <summary>Two maxima need three rounds.</summary>
    [Test]
    public void TwoMaximaNeedThreeRounds()
    {
        // Round 1: free = 900, each gets 300. A clamps to 100 (v -200), B to 250 (v -50), C to 300 (v 0).
        // Total -250 < 0 freezes A and B together. Round 2: only C, free = 900 - 100 - 250 = 550, C = 0 + 550 = 550.
        // Wait: frozen sum is 350, free is 550, so C takes 550 in round 2. Three rounds would need B to survive round 1;
        // that happens when A alone freezes, computed below instead (see next test). Here both freeze at once.
        var items = new List<FlexItem>
        {
            Item(1f, 0f, 0f, max: 100f),
            Item(1f, 0f, 0f, max: 250f),
            Item(1f, 0f, 0f),
        };
        FlexibleLengths.Resolve(items, 900f, 0f);
        Check(items, 100f, 250f, 550f);
    }

    /// <summary>Two maxima freeze in separate rounds.</summary>
    [Test]
    public void TwoMaximaFreezeInSeparateRounds()
    {
        // Round 1: free = 900, each takes 300. A clamps to 100 (violation -200), B to 400 so no violation, C no violation.
        // Total < 0 freezes only A. Round 2: free = 900 - 100 = 800, B and C each take 400.
        // B clamps to 250 (violation -150), C stays 400. Round 3: free = 900 - 100 - 250 = 550, C = 550.
        var items = new List<FlexItem>
        {
            Item(1f, 0f, 0f, max: 100f),
            Item(1f, 0f, 0f, max: 250f),
            Item(1f, 0f, 0f),
        };
        FlexibleLengths.Resolve(items, 900f, 30f); // gaps 60: available 840; round1 280 each; A freezes at 100; round2 free 740, each 370, B clamps 250; round3 free 490, C = 490
        Check(items, 100f, 250f, 490f);
    }

    /// <summary>Shrink in proportion to base.</summary>
    [Test]
    public void ShrinkInProportionToBase()
    {
        // Deficit = 400 - 300 = -100. Scaled factors are 300 and 100 (sum 400).
        // Item 0: 300 + (-100)*300/400 = 300 - 75 = 225. Item 1: 100 - 25 = 75.
        var items = new List<FlexItem> { Item(0f, 1f, 300f), Item(0f, 1f, 100f) };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 225f, 75f);
    }

    /// <summary>Shrink with edges scales by inner base.</summary>
    [Test]
    public void ShrinkWithEdgesScalesByInnerBase()
    {
        // Deficit = 200 - 150 = -50. Inner bases: 100-60 = 40 and 100-0 = 100 (sum 140).
        // Edge item loses 50*40/140 = 14.2857 -> 85.714. Plain item loses 50*100/140 = 35.714 -> 64.286.
        var items = new List<FlexItem> { Item(0f, 1f, 100f, edges: 60f), Item(0f, 1f, 100f) };
        FlexibleLengths.Resolve(items, 150f, 0f);
        Check(items, 85.71f, 64.29f);
    }

    /// <summary>Minima need several rounds.</summary>
    [Test]
    public void MinimaNeedSeveralRounds()
    {
        // Round 1: deficit = 300 - 450 = -150, scaled bases 150,150,150 -> each shrinks 50 to 100.
        // A clamps to min 140 (violation +40), B clamps to 120 (+20), total +60 > 0 freezes A and B.
        // Round 2: free = 300 - 140 - 120 = 40, C = 150 + 40*1 = 190? No: C's base is 150, scaled 150,
        // free = available - (140 + 120 + 150) = 300 - 410 = -110, C = 150 - 110 = 40.
        var items = new List<FlexItem>
        {
            Item(0f, 1f, 150f, min: 140f),
            Item(0f, 1f, 150f, min: 120f),
            Item(0f, 1f, 150f),
        };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 140f, 120f, 40f);
    }

    /// <summary>Minima freeze separately when only one fixes.</summary>
    [Test]
    public void MinimaFreezeSeparatelyWhenOnlyOneFixes()
    {
        // mainSize 300, bases 150 each. Round 1: deficit -150, each -> 100. A min 130 (+30), B and C at 100.
        // Total +30 > 0 freezes only A. Round 2: free = 300 - 130 - 150 - 150 = -130, B and C each halve it: 85.
        // B min is 90, so B clamps to 90 (+5), C stays 85. Round 3: free = 300 - 130 - 90 - 150 = -70, C = 80.
        var items = new List<FlexItem>
        {
            Item(0f, 1f, 150f, min: 130f),
            Item(0f, 1f, 150f, min: 90f),
            Item(0f, 1f, 150f),
        };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 130f, 90f, 80f);
    }

    /// <summary>Min and max violations in one round.</summary>
    [Test]
    public void MinAndMaxViolationsInOneRound()
    {
        // mainSize 1000. A: base 100, min 500, grow 1. B: base 100, max 200, grow 1. C: base 100, grow 1.
        // Hypotheticals: A = clamp(100) = 500, B = 100, C = 100. Sum 700 < 1000, growing.
        // A has Base 100 < Hypothetical 500: in the growing path the rule freezes items with Base > Hypothetical only,
        // so A stays flexible with flex base 100. Round 1: free = 1000 - 300 = 700, each gets 100 + 700/3 = 333.33.
        // A's min 500 clamps it to 500 (violation +166.67). B's max 200 clamps it to 200 (violation -133.33). C stays 333.33.
        // Total violation = +33.33 > 0, so in the sign rule only positive violations freeze: A freezes at 500.
        // Round 2: free = 1000 - (500 + 100 + 100) = 300. B and C each get 100 + 150 = 250.
        // B clamps to 200 (violation -50). Total -50 < 0 freezes B at 200.
        // Round 3: free = 1000 - (500 + 200 + 100) = 200. C = 100 + 200 = 300, no violation. Done.
        var items = new List<FlexItem>
        {
            Item(1f, 0f, 100f, min: 500f),
            Item(1f, 0f, 100f, max: 200f),
            Item(1f, 0f, 100f),
        };
        FlexibleLengths.Resolve(items, 1000f, 0f);
        Check(items, 500f, 200f, 300f);
    }

    /// <summary>Shrink factor zero keeps its size.</summary>
    [Test]
    public void ShrinkFactorZeroKeepsItsSize()
    {
        // Item 0 shrink 0 freezes at hypothetical 100. Deficit = 150 - 250 = -100 hits item 1 alone: 150 - 100 = 50.
        var items = new List<FlexItem> { Item(0f, 0f, 100f), Item(0f, 1f, 150f) };
        FlexibleLengths.Resolve(items, 150f, 0f);
        Check(items, 100f, 50f);
    }

    /// <summary>Grow factor zero keeps its size.</summary>
    [Test]
    public void GrowFactorZeroKeepsItsSize()
    {
        // Item 0 grow 0 freezes at 100. Free = 300 - 200 = 100 goes to item 1: 100 + 100 = 200.
        var items = new List<FlexItem> { Item(0f, 0f, 100f), Item(1f, 0f, 100f) };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 100f, 200f);
    }

    /// <summary>Margins and gaps come off first.</summary>
    [Test]
    public void MarginsAndGapsComeOffFirst()
    {
        // available = 400 - 20 (one gap) - margins (10+5 + 0+15 = 30) = 350.
        // Free = 350 - 200 = 150, split equally: each grows 75 -> 175 each.
        var items = new List<FlexItem>
        {
            Item(1f, 0f, 100f, margins: 10f, marginEnd: 5f),
            Item(1f, 0f, 100f, margins: 0f, marginEnd: 15f),
        };
        FlexibleLengths.Resolve(items, 400f, 20f);
        Check(items, 175f, 175f);
        float outer = 0f;
        foreach (var item in items) outer += item.OuterMain;
        Assert.AreEqual(400f - 20f, outer, Tol);
    }

    /// <summary>Exact fit does nothing.</summary>
    [Test]
    public void ExactFitDoesNothing()
    {
        // Hypotheticals sum to 300 = available, so shrinking with deficit 0: both stay at base.
        var items = new List<FlexItem> { Item(1f, 1f, 100f), Item(1f, 1f, 200f) };
        FlexibleLengths.Resolve(items, 300f, 0f);
        Check(items, 100f, 200f);
    }

    /// <summary>Single item takes whole line.</summary>
    [Test]
    public void SingleItemTakesWholeLine()
    {
        var items = new List<FlexItem> { Item(1f, 1f, 40f) };
        FlexibleLengths.Resolve(items, 250f, 30f);
        Check(items, 250f);
    }

    /// <summary>No items does nothing.</summary>
    [Test]
    public void NoItemsDoesNothing()
    {
        var items = new List<FlexItem>();
        Assert.DoesNotThrow(() => FlexibleLengths.Resolve(items, 100f, 10f));
        Assert.AreEqual(0, items.Count);
    }

    /// <summary>Na n sizes to hypothetical.</summary>
    [Test]
    public void NaNSizesToHypothetical()
    {
        // NaN mainSize: every item takes its hypothetical size.
        var items = new List<FlexItem>
        {
            Item(1f, 1f, 50f, min: 80f),
            Item(1f, 1f, 120f, max: 90f),
            Item(1f, 1f, 30f),
        };
        FlexibleLengths.Resolve(items, float.NaN, 10f);
        Check(items, 80f, 90f, 30f);
    }

    /// <summary>Zero main size shrinks to the floor.</summary>
    [Test]
    public void ZeroMainSizeShrinksToTheFloor()
    {
        // available 0. Deficit -300 split by scaled bases 200 and 100: -200 and -100 -> both 0.
        var items = new List<FlexItem> { Item(0f, 1f, 200f), Item(0f, 1f, 100f) };
        FlexibleLengths.Resolve(items, 0f, 0f);
        Check(items, 0f, 0f);
    }

    /// <summary>Huge and tiny factors stay finite.</summary>
    [Test]
    public void HugeAndTinyFactorsStayFinite()
    {
        var items = new List<FlexItem>
        {
            Item(1e30f, 1e-30f, 10f),
            Item(1e30f, 1e-30f, 20f),
            Item(1e-30f, 1e30f, 30f),
        };
        FlexibleLengths.Resolve(items, 100f, 0f);
        foreach (var item in items) Assert.IsTrue(float.IsFinite(item.Main), "finite");

        var shrinking = new List<FlexItem>
        {
            Item(1e-30f, 1e30f, 100f),
            Item(1e-30f, 1e30f, 100f),
        };
        FlexibleLengths.Resolve(shrinking, 50f, 0f);
        foreach (var item in shrinking) Assert.IsTrue(float.IsFinite(item.Main), "finite shrink");
        Check(shrinking, 25f, 25f);
    }

    /// <summary>Clamped base freezes at hypothetical.</summary>
    [Test]
    public void ClampedBaseFreezesAtHypothetical()
    {
        // Growing: item 0 base 200 over max 100 -> hypothetical 100, frozen from the start.
        // free = 400 - (100 + 100) = 200 for item 1 alone: 100 + 200 = 300.
        var growing = new List<FlexItem>
        {
            Item(1f, 0f, 200f, max: 100f),
            Item(1f, 0f, 100f),
        };
        FlexibleLengths.Resolve(growing, 400f, 0f);
        Check(growing, 100f, 300f);

        // Shrinking: item 0 base 50 under min 80 -> hypothetical 80, frozen.
        // free = 200 - (80 + 200) = -80 for item 1 alone: 200 - 80 = 120.
        var shrinking = new List<FlexItem>
        {
            Item(0f, 1f, 50f, min: 80f),
            Item(0f, 1f, 200f),
        };
        FlexibleLengths.Resolve(shrinking, 200f, 0f);
        Check(shrinking, 80f, 120f);
    }

    /// <summary>Seeded fuzz: random Lines Fill Exactly - never throws and stays bounded.</summary>
    [Test]
    public void SeededRandomLinesFillExactly()
    {
        var rng = new SeededRandom(20261223);
        for (int trial = 0; trial < 300; trial++)
        {
            int count = rng.Next(1, 7);
            var items = new List<FlexItem>();
            float margins = 0f;
            float gap = rng.Next(0, 21);
            for (int i = 0; i < count; i++)
            {
                float grow = 1f + (float)rng.NextDouble() * 3f; // always > 1 in sum when several items
                float baseSize = (float)rng.NextDouble() * 100f;
                float marginStart = (float)rng.NextDouble() * 10f;
                float marginEnd = (float)rng.NextDouble() * 10f;
                margins += marginStart + marginEnd;
                var item = Item(grow, 0f, baseSize, margins: marginStart, marginEnd: marginEnd);
                items.Add(item);
            }
            float baseSum = 0f;
            foreach (var item in items) baseSum += item.Base;
            float mainSize = margins + gap * (count - 1) + baseSum + (float)rng.NextDouble() * 1000f + 100f;
            FlexibleLengths.Resolve(items, mainSize, gap);
            float total = 0f;
            foreach (var item in items)
            {
                Assert.IsTrue(float.IsFinite(item.Main), $"trial {trial} finite");
                total += item.OuterMain;
            }
            Assert.AreEqual(mainSize - gap * (count - 1), total, 0.05f, $"trial {trial}");
        }
    }

    /// <summary>Five thousand items finish fast.</summary>
    [Test]
    public void FiveThousandItemsFinishFast()
    {
        var items = new List<FlexItem>();
        for (int i = 0; i < 5000; i++) items.Add(Item(1f + i % 3, 1f, 10f));
        var watch = Stopwatch.StartNew();
        FlexibleLengths.Resolve(items, 100000f, 0f);
        watch.Stop();
        Assert.Less(watch.ElapsedMilliseconds, 50, $"took {watch.ElapsedMilliseconds} ms");
        foreach (var item in items) Assert.IsTrue(float.IsFinite(item.Main));
    }
}
