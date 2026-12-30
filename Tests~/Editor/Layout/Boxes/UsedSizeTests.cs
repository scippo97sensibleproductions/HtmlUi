using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Boxes;

/// <summary>
/// Hand-computed used sizes for the Width, Height and Range rules, plus resilience cases
/// where hostile style values must still yield finite results without throwing.
/// </summary>
[TestFixture]
internal class UsedSizeTests
{
    private const float Tol = 0.01f;

    private readonly FakeBoxLayout Fake = new FakeBoxLayout(TestBoxes.Context());

    /// <summary>Answers with one fixed content range, so shrink-to-fit is tested against hand-computed space.</summary>
    private sealed class FixedMeasure(SizeRange range) : IBoxLayout
    {
        /// <summary>Not Implemented Exception.</summary>
        public LayoutContext Context => throw new NotImplementedException();
        public void ResolveEdges(LayoutBox box, float containingWidth) { }
        public SizeRange Measure(LayoutBox box) => range;
        public SizeRange MeasureContent(LayoutBox box) => range;
        /// <summary>Probes a box size without committing layout.</summary>
        public BoxResult Probe(LayoutBox box, in LayoutInput input) => throw new NotImplementedException();
        /// <summary>Lays out a box for real.</summary>
        public BoxResult Layout(LayoutBox box, in LayoutInput input) => throw new NotImplementedException();
    }

    /// <summary>A box with the given style and both edges resolved against the given containing width.</summary>
    private LayoutBox B(Action<ComputedStyle> style, float containingWidth = 0f, ReplacedSize? replaced = null)
    {
        var box = TestBoxes.Box(Display.Block, style);
        box.Replaced = replaced;
        Fake.ResolveEdges(box, containingWidth);
        return box;
    }

    /// <summary>Padding 5/10/15/20 (top/right/bottom/left) plus border 1/2/3/4, giving EdgesX 36 and EdgesY 24.</summary>
    private static void Edges(ComputedStyle s)
    {
        s.Padding = new Edges<Length>(Length.FromPx(5f), Length.FromPx(10f), Length.FromPx(15f), Length.FromPx(20f));
        s.BorderWidth = new Edges<float>(1f, 2f, 3f, 4f);
    }

    private static LayoutInput Fill(float containingWidth = 300f, float containingHeight = float.NaN,
        float? forcedWidth = null, float? forcedHeight = null, bool ignoreOwnHeight = false)
        => new(containingWidth, containingHeight, containingWidth, WidthMode.Fill, forcedWidth, forcedHeight, ignoreOwnHeight);

    private static LayoutInput Shrink(float containingWidth = 300f, float availableWidth = 300f,
        float containingHeight = float.NaN, float? forcedWidth = null, float? forcedHeight = null, bool ignoreOwnHeight = false)
        => new(containingWidth, containingHeight, availableWidth, WidthMode.ShrinkToFit, forcedWidth, forcedHeight, ignoreOwnHeight);

    /// <summary>Width is.</summary>
    private void WidthIs(float expected, LayoutBox box, LayoutInput input, IBoxLayout boxes = null)
        => Assert.AreEqual(expected, UsedSize.Width(box, input, boxes ?? Fake), Tol);

    /// <summary>Height is.</summary>
    private static void HeightIs(float expected, LayoutBox box, LayoutInput input, float width)
    {
        float? actual = UsedSize.Height(box, input, width);
        Assert.IsTrue(actual.HasValue, "Height returned null");
        Assert.AreEqual(expected, actual.Value, Tol);
    }

    // ---- Width rule 1: forced ----

    [Test] public void ForcedWidthWinsOverStyle() => WidthIs(50f, B(s => s.Width = Length.FromPx(120f)), Fill(forcedWidth: 50f));

    [Test] public void ForcedWidthIsFlooredAtHorizontalEdges() => WidthIs(36f, B(Edges), Fill(forcedWidth: 10f));

    [Test] public void ForcedWidthIgnoresMinAndMax() => WidthIs(40f,
        B(s => { s.MinWidth = Length.FromPx(100f); s.MaxWidth = Length.FromPx(90f); }), Fill(forcedWidth: 40f));

    [Test] public void NegativeForcedWidthBecomesTheEdges() => WidthIs(36f, B(Edges), Fill(forcedWidth: -50f));

    [Test] public void NaNForcedWidthBecomesTheEdges() => WidthIs(36f, B(Edges), Fill(forcedWidth: float.NaN));

    // ---- Width rule 2: specified ----

    [Test] public void SpecifiedWidthContentBoxAddsEdges() => WidthIs(146f,
        B(s => { Edges(s); s.Width = Length.FromPx(110f); }), Fill());

    [Test] public void SpecifiedWidthBorderBoxIsClampedAtEdges() => WidthIs(36f,
        B(s => { Edges(s); s.BoxSizing = BoxSizing.BorderBox; s.Width = Length.FromPx(20f); }), Fill());

    [Test] public void SpecifiedPercentWidthUsesContainingWidth() => WidthIs(150f,
        B(s => s.Width = Length.FromPercent(50f)), Fill(containingWidth: 300f));

    [Test] public void SpecifiedWidthIsClampedByMaxWidth() => WidthIs(80f,
        B(s => { s.Width = Length.FromPx(110f); s.MaxWidth = Length.FromPx(80f); }), Fill());

    [Test] public void SpecifiedWidthIsRaisedByMinWidth() => WidthIs(90f,
        B(s => { s.Width = Length.FromPx(40f); s.MinWidth = Length.FromPx(90f); }), Fill());

    [Test] public void MinWidthWinsOverSmallerMaxWidth() => WidthIs(120f,
        B(s => { s.Width = Length.FromPx(50f); s.MinWidth = Length.FromPx(120f); s.MaxWidth = Length.FromPx(80f); }), Fill());

    // ---- Width rule 3: ratio from a known height ----

    [Test] public void AspectRatioWithSpecifiedHeightContentBox() => WidthIs(196f, // content width 160 plus EdgesX 36
        B(s => { Edges(s); s.AspectRatio = 2f; s.Height = Length.FromPx(80f); }), Fill());

    [Test] public void AspectRatioWithSpecifiedHeightBorderBox() => WidthIs(160f,
        B(s => { Edges(s); s.BoxSizing = BoxSizing.BorderBox; s.AspectRatio = 2f; s.Height = Length.FromPx(80f); }), Fill());

    [Test] public void AspectRatioWithForcedHeight() => WidthIs(128f, // (70-24)*2 + 36
        B(s => { Edges(s); s.AspectRatio = 2f; }), Fill(forcedHeight: 70f));

    [Test] public void AspectRatioWidthIsClampedByMaxWidth() => WidthIs(100f,
        B(s => { s.AspectRatio = 2f; s.Height = Length.FromPx(80f); s.MaxWidth = Length.FromPx(100f); }), Fill());

    [Test] public void WidthFromPercentHeightWhenContainingHeightKnown() => WidthIs(120f,
        B(s => { s.AspectRatio = 2f; s.Height = Length.FromPercent(50f); }), Fill(containingHeight: 120f));

    [Test] public void WidthFromPercentHeightFallsThroughWhenContainingHeightNaN() => WidthIs(50f,
        B(s => { s.AspectRatio = 2f; s.Height = Length.FromPercent(50f); s.MaxWidth = Length.FromPx(50f); }),
        Fill(containingHeight: float.NaN));

    [Test] public void IgnoreOwnHeightSkipsSpecifiedHeightForWidth() => WidthIs(300f,
        B(s => { s.AspectRatio = 2f; s.Height = Length.FromPx(80f); }), Fill(ignoreOwnHeight: true));

    // ---- Width rule 4: replaced ----

    [Test] public void ImageNaturalSizeIncludingEdges() => WidthIs(236f,
        B(Edges, replaced: new ReplacedSize(200f, 100f, true)), Fill());

    [Test] public void ImageWithMaxWidthKeepsRatio() // 200x100 with max-width 50 -> 50x25
    {
        var box = B(s => s.MaxWidth = Length.FromPx(50f), replaced: new ReplacedSize(200f, 100f, true));
        WidthIs(50f, box, Fill());
        HeightIs(25f, box, Fill(), 50f);
    }

    [Test] public void ImageWithMaxHeightShrinksWidthToo() // 200x100 with max-height 20 -> 40x20
    {
        var box = B(s => s.MaxHeight = Length.FromPx(20f), replaced: new ReplacedSize(200f, 100f, true));
        WidthIs(40f, box, Fill());
        HeightIs(20f, box, Fill(), 40f);
    }

    [Test] public void ImageWithPercentWidthOf300() // 200x100 at width 50% of 300 -> 150x75
    {
        var box = B(s => s.Width = Length.FromPercent(50f), replaced: new ReplacedSize(200f, 100f, true));
        WidthIs(150f, box, Fill(containingWidth: 300f));
        HeightIs(75f, box, Fill(containingWidth: 300f), 150f);
    }

    [Test] public void ImageWithSpecifiedHeight40() // 200x100 with height 40 -> 80x40
    {
        var box = B(s => s.Height = Length.FromPx(40f), replaced: new ReplacedSize(200f, 100f, true));
        WidthIs(80f, box, Fill());
        HeightIs(40f, box, Fill(), 80f);
    }

    [Test] public void ImageWithoutRatioKeepsNaturalWidthUnderMaxHeight()
    {
        var box = B(s => s.MaxHeight = Length.FromPx(20f), replaced: new ReplacedSize(200f, 100f, false));
        WidthIs(200f, box, Fill());
        HeightIs(20f, box, Fill(), 200f);
    }

    [Test] public void ImageWithStyleAspectRatioOverridesNaturalRatio()
    {
        var box = B(s => { s.AspectRatio = 4f; s.Height = Length.FromPx(50f); }, replaced: new ReplacedSize(200f, 100f, true));
        WidthIs(200f, box, Fill());
        HeightIs(50f, box, Fill(), 200f);
    }

    // ---- Width rules 5-6: Fill and shrink-to-fit ----

    [Test] public void FillSubtractsMargins() // 300 - 10 - 20 = 270
    {
        var box = B(s => s.Margin = new Edges<Length>(Length.Zero, Length.FromPx(20f), Length.Zero, Length.FromPx(10f)), containingWidth: 300f);
        WidthIs(270f, box, Fill(containingWidth: 300f));
    }

    [Test] public void FillWidthIsClampedByMaxWidth() => WidthIs(100f,
        B(s => s.MaxWidth = Length.FromPx(100f)), Fill(containingWidth: 300f));

    [Test] public void FillSubtractsNegativeMargins() => WidthIs(316f,
        B(s => s.Margin = new Edges<Length>(Length.Zero, Length.FromPx(-8f), Length.Zero, Length.FromPx(-8f)), containingWidth: 300f),
        Fill(containingWidth: 300f));

    [Test] public void ShrinksToFitWithLittleSpace() => WidthIs(50f,
        B(s => { }), Shrink(availableWidth: 50f), new FixedMeasure(new SizeRange(50f, 120f))); // min-content

    [Test] public void ShrinksToFitWithMuchSpace() => WidthIs(120f,
        B(s => { }), Shrink(availableWidth: 300f), new FixedMeasure(new SizeRange(50f, 120f))); // max-content

    [Test] public void ShrinksToFitWithMiddleSpace() => WidthIs(80f,
        B(s => { }), Shrink(availableWidth: 80f), new FixedMeasure(new SizeRange(50f, 120f)));

    [Test] public void SpecifiedWidthWinsOverShrinkToFit() => WidthIs(120f,
        B(s => { s.Width = Length.FromPx(120f); s.MinWidth = Length.FromPx(50f); }),
        new LayoutInput(300f, float.NaN, 50f, WidthMode.ShrinkToFit), new FixedMeasure(new SizeRange(50f, 120f)));

    [Test] public void ShrinksToFitSubtractsMargins() // space 90-10-20=60, between min 30 and max 120
    {
        var box = B(s => s.Margin = new Edges<Length>(Length.Zero, Length.FromPx(20f), Length.Zero, Length.FromPx(10f)), containingWidth: 300f);
        WidthIs(60f, box, Shrink(availableWidth: 90f), new FixedMeasure(new SizeRange(30f, 120f)));
    }

    [Test] public void ShrinksToFitEmptyBoxWithLittleSpace() => WidthIs(0f,
        B(s => { }), Shrink(availableWidth: 50f), new FixedMeasure(new SizeRange(0f, 0f)));

    [Test] public void ShrinksToFitEmptyBoxWithMuchSpace() => WidthIs(0f,
        B(s => { }), Shrink(availableWidth: 300f), new FixedMeasure(new SizeRange(0f, 0f)));

    // ---- Height rules ----

    [Test] public void ForcedHeightWinsOverStyle() => HeightIs(30f,
        B(s => s.Height = Length.FromPx(90f)), Fill(forcedHeight: 30f), 100f);

    [Test] public void ForcedHeightIsFlooredAtVerticalEdges() => HeightIs(24f, B(Edges), Fill(forcedHeight: 10f), 100f);

    [Test] public void SpecifiedHeightContentBoxAddsEdges() => HeightIs(104f,
        B(s => { Edges(s); s.Height = Length.FromPx(80f); }), Fill(), 100f);

    [Test] public void SpecifiedHeightBorderBoxIsClampedAtEdges() => HeightIs(24f,
        B(s => { Edges(s); s.BoxSizing = BoxSizing.BorderBox; s.Height = Length.FromPx(10f); }), Fill(), 100f);

    [Test] public void SpecifiedPercentHeightUsesContainingHeight() => HeightIs(60f,
        B(s => s.Height = Length.FromPercent(50f)), Fill(containingHeight: 120f), 100f);

    [Test] public void SpecifiedPercentHeightWithNaNContainingHeightIsNull() =>
        Assert.IsNull(UsedSize.Height(B(s => s.Height = Length.FromPercent(50f)), Fill(), 100f));

    [Test] public void SpecifiedHeightIsClampedByMaxHeight() => HeightIs(40f,
        B(s => { s.Height = Length.FromPx(90f); s.MaxHeight = Length.FromPx(40f); }), Fill(), 100f);

    [Test] public void AspectRatioDeterminesHeightContentBox() => HeightIs(86f,
        B(s => { Edges(s); s.AspectRatio = 2f; }), Fill(), 160f); // (160-36)/2 + 24

    [Test] public void AspectRatioDeterminesHeightBorderBox() => HeightIs(80f,
        B(s => { Edges(s); s.BoxSizing = BoxSizing.BorderBox; s.AspectRatio = 2f; }), Fill(), 160f); // 160/2

    [Test] public void AspectRatioHeightIsClampedByMaxHeight() => HeightIs(60f,
        B(s => { s.AspectRatio = 2f; s.MaxHeight = Length.FromPx(60f); }), Fill(), 200f);

    [Test] public void AspectRatioInFillModeMakesHeightHalfOfWidth()
    {
        var box = B(s => s.AspectRatio = 2f);
        WidthIs(300f, box, Fill(containingWidth: 300f));
        HeightIs(150f, box, Fill(containingWidth: 300f), 300f);
    }

    [Test] public void ImageHeightFromRatio() => HeightIs(74f,
        B(Edges, replaced: new ReplacedSize(200f, 100f, true)), Fill(), 136f); // (136-36)/2 + 24

    [Test] public void ImageHeightClampedByMaxHeight() => HeightIs(20f,
        B(s => s.MaxHeight = Length.FromPx(20f), replaced: new ReplacedSize(200f, 100f, true)), Fill(), 200f);

    [Test] public void ImageWithoutRatioUsesNaturalHeight() => HeightIs(124f,
        B(Edges, replaced: new ReplacedSize(200f, 100f, false)), Fill(), 236f);

    [Test] public void IgnoreOwnHeightGivesContentHeight() =>
        Assert.IsNull(UsedSize.Height(B(s => s.Height = Length.FromPx(90f)), Fill(ignoreOwnHeight: true), 150f));

    [Test] public void IgnoreOwnHeightWithAspectRatioSkipsClamp() => HeightIs(100f,
        B(s => { s.AspectRatio = 2f; s.MaxHeight = Length.FromPx(30f); }), Fill(ignoreOwnHeight: true), 200f);

    [Test] public void IgnoreOwnHeightWithImageSkipsClamp() => HeightIs(100f,
        B(s => s.MaxHeight = Length.FromPx(20f), replaced: new ReplacedSize(200f, 100f, true)),
        Fill(ignoreOwnHeight: true), 200f);

    [Test] public void AutoHeightWithoutRatioOrImageIsNull() =>
        Assert.IsNull(UsedSize.Height(B(s => { }), Fill(), 100f));

    // ---- Range ----

    [Test] public void RangeOfSpecifiedWidthIsThatWidth()
    {
        SizeRange r = UsedSize.Range(B(s => s.Width = Length.FromPx(120f)), new SizeRange(10f, 500f));
        Assert.AreEqual(120f, r.Min, Tol);
        Assert.AreEqual(120f, r.Max, Tol);
    }

    [Test] public void RangeOfPercentWidthFallsToContent()
    {
        SizeRange r = UsedSize.Range(B(s => s.Width = Length.FromPercent(50f)), new SizeRange(30f, 200f));
        Assert.AreEqual(30f, r.Min, Tol);
        Assert.AreEqual(200f, r.Max, Tol);
    }

    [Test] public void RangeOfAspectRatioWithHeightIsFixed()
    {
        SizeRange r = UsedSize.Range(B(s => { s.AspectRatio = 2f; s.Height = Length.FromPx(80f); }), new SizeRange(10f, 999f));
        Assert.AreEqual(160f, r.Min, Tol);
        Assert.AreEqual(160f, r.Max, Tol);
    }

    [Test] public void RangeClampsContentByMaxWidth()
    {
        SizeRange r = UsedSize.Range(B(s => s.MaxWidth = Length.FromPx(80f)), new SizeRange(30f, 200f));
        Assert.AreEqual(30f, r.Min, Tol);
        Assert.AreEqual(80f, r.Max, Tol);
    }

    [Test] public void RangeOfImageWithPercentWidthShrinksToEdges()
    {
        var box = B(s => s.Width = Length.FromPercent(50f), replaced: new ReplacedSize(200f, 100f, true));
        SizeRange r = UsedSize.Range(box, new SizeRange(30f, 200f));
        Assert.AreEqual(0f, r.Min, Tol); // EdgesX
        Assert.AreEqual(200f, r.Max, Tol);
    }

    [Test] public void RangeOfImageWithPercentMaxWidthShrinksToEdges()
    {
        var box = B(s => s.MaxWidth = Length.FromPercent(50f), replaced: new ReplacedSize(200f, 100f, true));
        SizeRange r = UsedSize.Range(box, new SizeRange(30f, 200f));
        Assert.AreEqual(0f, r.Min, Tol);
        Assert.AreEqual(200f, r.Max, Tol);
    }

    [Test] public void RangeLetsMinWidthWinOverMaxWidth()
    {
        SizeRange r = UsedSize.Range(B(s => { s.MinWidth = Length.FromPx(150f); s.MaxWidth = Length.FromPx(80f); }), new SizeRange(30f, 200f));
        Assert.AreEqual(150f, r.Min, Tol);
        Assert.AreEqual(150f, r.Max, Tol);
    }

    // ---- Resilience ----

    [Test] public void StyleRatioZeroNegativeAndNaNAreIgnored()
    {
        foreach (float ratio in new[] { 0f, -2f, float.NaN, float.PositiveInfinity })
        {
            var box = B(s => { s.AspectRatio = ratio; s.Width = Length.FromPx(90f); });
            Assert.IsNull(UsedSize.Height(box, Fill(), 90f), $"ratio {ratio}");
            WidthIs(90f, box, Fill());
        }
        HeightIs(30f, B(s => { s.AspectRatio = 3f; s.Width = Length.FromPx(90f); }), Fill(), 90f);
    }

    /// <summary>Hostile style values give finite sizes.</summary>
    [TestCase(0f)] [TestCase(-5f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
    [TestCase(1e9f)]
    public void HostileStyleValuesGiveFiniteSizes(float value)
    {
        float[] bad = { value, -value, 0f };
        foreach (float v in bad)
        {
            var box = B(s =>
            {
                s.Width = Length.FromPx(v);
                s.Height = Length.FromPx(v);
                s.MinWidth = Length.FromPx(v);
                s.MaxWidth = Length.FromPx(v);
                s.MaxHeight = Length.FromPx(v);
            });
            float w = UsedSize.Width(box, Fill(), Fake);
            Assert.IsTrue(float.IsFinite(w) && w >= 0f, $"width {w} for {v}");
            float? h = UsedSize.Height(box, Fill(), w);
            Assert.IsTrue(h is null || (float.IsFinite(h.Value) && h.Value >= 0f), $"height {h} for {v}");
            SizeRange r = UsedSize.Range(box, new SizeRange(-v, v));
            Assert.IsTrue(float.IsFinite(r.Min) && float.IsFinite(r.Max) && r.Min <= r.Max, $"range {r} for {v}");
        }
    }

    [Test] public void FuzzNeverThrowsAndAlwaysFinite()
    {
        var rng = new SeededRandom(12345);
        float[] pool = { 0f, -1f, -1000f, 1f, 7f, 50f, 133.5f, 1e9f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        float Pick() => pool[rng.Next(pool.Length)];
        Length PickLength() => rng.Next(3) switch
        {
            0 => Length.FromPx(Pick()),
            1 => Length.FromPercent(Pick()),
            _ => Length.Auto,
        };
        for (int i = 0; i < 2000; i++)
        {
            float aspect = Pick();
            var box = B(s =>
            {
                s.Width = PickLength();
                s.Height = PickLength();
                s.MinWidth = PickLength();
                s.MaxWidth = rng.Next(2) == 0 ? Length.None : PickLength();
                s.MinHeight = PickLength();
                s.MaxHeight = rng.Next(2) == 0 ? Length.None : PickLength();
                s.BoxSizing = rng.Next(2) == 0 ? BoxSizing.ContentBox : BoxSizing.BorderBox;
                s.AspectRatio = rng.Next(3) switch { 0 => null, 1 => aspect, _ => Pick() };
                s.Padding = new Edges<Length>(Length.FromPx(Pick()), Length.FromPx(Pick()), Length.FromPx(Pick()), Length.FromPx(Pick()));
                s.Margin = new Edges<Length>(Length.FromPx(Pick()), Length.FromPx(Pick()), Length.FromPx(Pick()), Length.FromPx(Pick()));
            }, containingWidth: Pick());
            if (rng.Next(2) == 0)
                box.Replaced = new ReplacedSize(Pick(), Pick(), rng.Next(2) == 0);
            LayoutInput input = new(Pick(), Pick(), Pick(),
                rng.Next(2) == 0 ? WidthMode.Fill : WidthMode.ShrinkToFit,
                rng.Next(3) == 0 ? Pick() : null, rng.Next(3) == 0 ? Pick() : null, rng.Next(2) == 0);
            float w = UsedSize.Width(box, input, Fake);
            Assert.IsTrue(float.IsFinite(w) && w >= 0f, $"width {w} at iteration {i}");
            float? h = UsedSize.Height(box, input, w);
            Assert.IsTrue(h is null || (float.IsFinite(h.Value) && h.Value >= 0f), $"height {h} at iteration {i}");
            SizeRange r = UsedSize.Range(box, new SizeRange(Pick(), Pick()));
            Assert.IsTrue(float.IsFinite(r.Min) && float.IsFinite(r.Max) && r.Min <= r.Max, $"range {r} at iteration {i}");
        }
    }

    [Test] public void LoadThousandsOfBoxesComplete()
    {
        for (int i = 0; i < 5000; i++)
        {
            var box = B(s => { s.Width = Length.FromPx(10f + i % 97); s.AspectRatio = 2f; },
                replaced: new ReplacedSize(200f, 100f, true));
            float w = UsedSize.Width(box, Fill(), Fake);
            Assert.IsTrue(float.IsFinite(w));
            float? h = UsedSize.Height(box, Fill(), w);
            Assert.IsTrue(h is null || float.IsFinite(h.Value));
            SizeRange r = UsedSize.Range(box, new SizeRange(i % 50, 500f));
            Assert.IsTrue(float.IsFinite(r.Min) && float.IsFinite(r.Max) && r.Min <= r.Max);
        }
    }

    [TestCase(LengthKind.MinContent, 50f)]
    [TestCase(LengthKind.MaxContent, 120f)]
    [TestCase(LengthKind.FitContent, 80f)]
    public void ContentWidthsAlsoHoldInABoxThatWouldFillItsParent(LengthKind kind, float expected) => WidthIs(expected,
        B(s => s.Width = new Length(kind, 0f, 0f)), new LayoutInput(80f, float.NaN, 80f, WidthMode.Fill), new FixedMeasure(new SizeRange(50f, 120f)));
}
