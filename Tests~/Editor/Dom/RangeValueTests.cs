using System;
using System.Globalization;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Hand-computed checks of range arithmetic: defaults, stepping, snapping and text.</summary>
/// <remarks>
/// Expected values are worked out from the HTML range rules by hand. Several tests use
/// asymmetric min, max and step so a swapped axis, a wrong sign or an off-by-one step
/// would show immediately, and negative ranges catch ordering mistakes.
/// </remarks>
[TestFixture]
internal sealed class RangeValueTests
{
    /// <summary>Range.</summary>
    private static Element Range(string attrs)
    {
        Document doc = HtmlParser.Parse("<body><input id=r type=range " + attrs + "></body>", "t.html", new DiagnosticBag());
        return doc.GetElementById("r");
    }

    private static RangeValue Of(string attrs) => RangeValue.Of(Range(attrs));

    // --- Defaults and basic parsing ---

    [Test]
    public void DefaultsAreZeroToHundredStepOneValueFifty()
    {
        RangeValue r = Of("");
        Assert.AreEqual(0, r.Min);
        Assert.AreEqual(100, r.Max);
        Assert.AreEqual(1, r.Step);
        Assert.AreEqual(50, r.Value);
        Assert.AreEqual("50", r.Text);
    }

    /// <summary>Explicit min max step value are read.</summary>
    [Test]
    public void ExplicitMinMaxStepValueAreRead()
    {
        RangeValue r = Of("min=10 max=20 step=2 value=16");
        Assert.AreEqual(10, r.Min);
        Assert.AreEqual(20, r.Max);
        Assert.AreEqual(2, r.Step);
        Assert.AreEqual(16, r.Value);
    }

    /// <summary>Default value is middle of range.</summary>
    [Test]
    public void DefaultValueIsMiddleOfRange()
    {
        // min 3, max 10: middle is 6.5, steps of 4 from 3 are 3, 7 -> nearest is 7.
        RangeValue r = Of("min=3 max=10 step=4");
        Assert.AreEqual(7, r.Value);
    }

    /// <summary>Default value is middle with step one.</summary>
    [Test]
    public void DefaultValueIsMiddleWithStepOne()
    {
        // min 0, max 10: middle 5.
        RangeValue r = Of("min=0 max=10");
        Assert.AreEqual(5, r.Value);
    }

    /// <summary>Default value negative range middle.</summary>
    [Test]
    public void DefaultValueNegativeRangeMiddle()
    {
        // min -20, max 20: middle 0, step 5 from -20 hits 0 exactly.
        RangeValue r = Of("min=-20 max=20 step=5");
        Assert.AreEqual(0, r.Value);
        Assert.AreEqual("0", r.Text);
    }

    // --- Snapping to steps: min=3 max=10 step=4 (reachable 3, 7; 10 is not on a step) ---

    [Test]
    public void ValueAtMaxSnapsDownToLastFittingStep()
    {
        // Steps from 3: 3, 7, 11... 11 exceeds max 10, so 10 snaps to 7, never up past max.
        RangeValue r = Of("min=3 max=10 step=4 value=10");
        Assert.AreEqual(7, r.Value);
    }

    /// <summary>Value eight snaps to seven.</summary>
    [Test]
    public void ValueEightSnapsToSeven()
    {
        // 8 is 1 from 7 and 3 from 11 -> 7.
        RangeValue r = Of("min=3 max=10 step=4 value=8");
        Assert.AreEqual(7, r.Value);
    }

    /// <summary>Value five is tie between three and seven goes up.</summary>
    [Test]
    public void ValueFiveIsTieBetweenThreeAndSevenGoesUp()
    {
        // 5 is exactly midway between 3 and 7; ties go up -> 7. A wrong tie rule gives 3.
        RangeValue r = Of("min=3 max=10 step=4 value=5");
        Assert.AreEqual(7, r.Value);
    }

    /// <summary>Value four snaps to three.</summary>
    [Test]
    public void ValueFourSnapsToThree()
    {
        // 4 is 1 from 3, 3 from 7 -> 3.
        RangeValue r = Of("min=3 max=10 step=4 value=4");
        Assert.AreEqual(3, r.Value);
    }

    /// <summary>Value below min clamps to min.</summary>
    [Test]
    public void ValueBelowMinClampsToMin()
    {
        RangeValue r = Of("min=3 max=10 step=4 value=-50");
        Assert.AreEqual(3, r.Value);
    }

    /// <summary>Value above max clamps then snaps.</summary>
    [Test]
    public void ValueAboveMaxClampsThenSnaps()
    {
        RangeValue r = Of("min=3 max=10 step=4 value=500");
        Assert.AreEqual(7, r.Value);
    }

    /// <summary>Step larger than span only min reachable.</summary>
    [Test]
    public void StepLargerThanSpanOnlyMinReachable()
    {
        // min 0, max 5, step 10: only 0 fits; value 5 must not reach 10.
        RangeValue r = Of("min=0 max=5 step=10 value=5");
        Assert.AreEqual(0, r.Value);
    }

    /// <summary>Step larger than span step by stays at min.</summary>
    [Test]
    public void StepLargerThanSpanStepByStaysAtMin()
    {
        RangeValue r = Of("min=2 max=9 step=100 value=9");
        Assert.AreEqual(2, r.StepBy(1).Value);
        Assert.AreEqual(2, r.StepBy(-1).Value);
    }

    // --- Negative ranges and sign/order ---

    [Test]
    public void NegativeRangeSnapsFromMinUpward()
    {
        // min -10, step 3: -10, -7, -4, -1, 2... value -6 is 1 from -7, 2 from -4 -> -7.
        // Counting from 0 instead would give -6, so this catches the anchor.
        RangeValue r = Of("min=-10 max=10 step=3 value=-6");
        Assert.AreEqual(-7, r.Value);
    }

    /// <summary>Negative range tie goes up.</summary>
    [Test]
    public void NegativeRangeTieGoesUp()
    {
        // min -10, step 4: -10, -6, -2... value -8 ties between -10 and -6 -> -6 (up).
        RangeValue r = Of("min=-10 max=10 step=4 value=-8");
        Assert.AreEqual(-6, r.Value);
    }

    /// <summary>Negative values only range.</summary>
    [Test]
    public void NegativeValuesOnlyRange()
    {
        // min -100, max -10, step 10, value -55: steps -100,-90,...,-60,-50 -> -55 is a tie -> -50.
        RangeValue r = Of("min=-100 max=-10 step=10 value=-55");
        Assert.AreEqual(-50, r.Value);
    }

    /// <summary>Fraction negative range.</summary>
    [Test]
    public void FractionNegativeRange()
    {
        // Value -50 in [-100, -10]: (-50 + 100) / 90 = 50/90.
        RangeValue r = Of("min=-100 max=-10 step=10 value=-55");
        Assert.AreEqual(50.0 / 90.0, r.Fraction, 1e-12);
    }

    // --- Decimal steps ---

    [Test]
    public void DecimalStepTenthSnapsAndFormats()
    {
        // min 0, step 0.1: value 0.26 -> 0.3 (0.26/0.1 = 2.6 -> 3 steps). Text must be "0.3", not noise.
        RangeValue r = Of("min=0 max=1 step=0.1 value=0.26");
        Assert.AreEqual(0.3, r.Value, 1e-12);
        Assert.AreEqual("0.3", r.Text);
    }

    /// <summary>Decimal step tenth times three is exact text.</summary>
    [Test]
    public void DecimalStepTenthTimesThreeIsExactText()
    {
        RangeValue r = Of("min=0 max=1 step=0.1 value=0");
        Assert.AreEqual("0.3", r.WithValue(0.1 * 3).Text);
    }

    /// <summary>Decimal step hundredths.</summary>
    [Test]
    public void DecimalStepHundredths()
    {
        // step 0.05: steps 0, 0.05, 0.10... value 0.12 -> 0.10 (2.4 steps -> 2).
        RangeValue r = Of("min=0 max=1 step=0.05 value=0.12");
        Assert.AreEqual(0.10, r.Value, 1e-12);
        Assert.AreEqual("0.1", r.Text);
    }

    /// <summary>Decimal step hundredths tie.</summary>
    [Test]
    public void DecimalStepHundredthsTie()
    {
        // value 0.125 with step 0.05: 2.5 steps, tie up -> 3 steps = 0.15.
        RangeValue r = Of("min=0 max=1 step=0.05 value=0.125");
        Assert.AreEqual(0.15, r.Value, 1e-12);
        Assert.AreEqual("0.15", r.Text);
    }

    /// <summary>Decimal min anchors steps.</summary>
    [Test]
    public void DecimalMinAnchorsSteps()
    {
        // min 0.2, step 0.05: steps 0.2, 0.25, 0.3. Value 0.27 -> 0.25 (1.4 from min -> 1 step).
        // Anchoring at 0 would give 0.25 too; use 0.28: from 0.2 it is 1.6 steps -> 0.30,
        // from 0 it would be 5.6 steps -> 0.30 as well, so value 0.23: from 0.2 -> 1 step = 0.25,
        // from zero anchor 4.6 -> 0.25. The distinguishing case is value 0.22: from min 0.4 steps -> 0.20,
        // from zero 4.4 steps -> 0.20. Truly distinguishing: min 0.03 step 0.1, value 0.07:
        // from min (0.07-0.03)/0.1 = 0.4 -> 0 steps -> 0.03; from zero -> 0.1. So value 0.07 must give 0.03.
        RangeValue r = Of("min=0.03 max=1 step=0.1 value=0.07");
        Assert.AreEqual(0.03, r.Value, 1e-12);
        Assert.AreEqual("0.03", r.Text);
    }

    // --- step="any" ---

    [Test]
    public void StepAnyIsZeroAndUnconstrained()
    {
        RangeValue r = Of("min=0 max=10 step=any value=3.14159");
        Assert.AreEqual(0, r.Step);
        Assert.AreEqual(3.14159, r.Value, 1e-12);
    }

    /// <summary>Step any still clamps.</summary>
    [Test]
    public void StepAnyStillClamps()
    {
        RangeValue r = Of("min=0 max=10 step=any value=999");
        Assert.AreEqual(10, r.Value);
        RangeValue below = Of("min=0 max=10 step=any value=-3");
        Assert.AreEqual(0, below.Value);
    }

    /// <summary>Step any default value is middle.</summary>
    [Test]
    public void StepAnyDefaultValueIsMiddle()
    {
        RangeValue r = Of("min=-4 max=8 step=any");
        Assert.AreEqual(2, r.Value);
    }

    /// <summary>Step any step by is one percent of span.</summary>
    [Test]
    public void StepAnyStepByIsOnePercentOfSpan()
    {
        // Span 200, one percent is 2. From 50, +3 steps -> 56.
        RangeValue r = Of("min=0 max=200 step=any value=50");
        Assert.AreEqual(56, r.StepBy(3).Value);
        Assert.AreEqual(48, r.StepBy(-1).Value);
    }

    /// <summary>Step any step by clamps at ends.</summary>
    [Test]
    public void StepAnyStepByClampsAtEnds()
    {
        RangeValue r = Of("min=0 max=10 step=any value=9.95");
        // One percent of 10 is 0.1; 9.95 + 0.1 = 10.05 -> clamp 10.
        Assert.AreEqual(10, r.StepBy(1).Value);
        Assert.AreEqual(0, Of("min=0 max=10 step=any value=0.05").StepBy(-1).Value);
    }

    /// <summary>Step any text trims to six decimals.</summary>
    [Test]
    public void StepAnyTextTrimsToSixDecimals()
    {
        RangeValue r = Of("min=0 max=10 step=any value=3.1415926535");
        // At most 6 decimals, trailing noise trimmed: 3.141593 rounded to 6 places.
        Assert.AreEqual("3.141593", r.Text);
    }

    // --- Malformed attributes ---

    [Test]
    public void MalformedMinFallsBackToZero()
    {
        RangeValue r = Of("min=abc max=10 value=4");
        Assert.AreEqual(0, r.Min);
        Assert.AreEqual(4, r.Value);
    }

    /// <summary>Malformed max falls back to hundred.</summary>
    [Test]
    public void MalformedMaxFallsBackToHundred()
    {
        RangeValue r = Of("min=0 max=xyz value=150");
        Assert.AreEqual(100, r.Max);
        Assert.AreEqual(100, r.Value);
    }

    /// <summary>Malformed value falls back to middle.</summary>
    [Test]
    public void MalformedValueFallsBackToMiddle()
    {
        RangeValue r = Of("min=20 max=60 value=nope");
        Assert.AreEqual(40, r.Value);
    }

    /// <summary>Malformed step falls back to one.</summary>
    [Test]
    public void MalformedStepFallsBackToOne()
    {
        RangeValue r = Of("min=0 max=10 step=fast value=4");
        Assert.AreEqual(1, r.Step);
        Assert.AreEqual(4, r.Value);
    }

    /// <summary>Zero step falls back to one.</summary>
    [Test]
    public void ZeroStepFallsBackToOne()
    {
        RangeValue r = Of("min=0 max=10 step=0 value=4");
        Assert.AreEqual(1, r.Step);
    }

    /// <summary>Negative step falls back to one.</summary>
    [Test]
    public void NegativeStepFallsBackToOne()
    {
        RangeValue r = Of("min=0 max=10 step=-3 value=4");
        Assert.AreEqual(1, r.Step);
        Assert.AreEqual(4, r.Value);
    }

    /// <summary>Empty attributes fall back to defaults.</summary>
    [Test]
    public void EmptyAttributesFallBackToDefaults()
    {
        RangeValue r = Of("min= max= step= value=");
        Assert.AreEqual(0, r.Min);
        Assert.AreEqual(100, r.Max);
        Assert.AreEqual(1, r.Step);
        Assert.AreEqual(50, r.Value);
    }

    /// <summary>Comma decimal is not a valid number.</summary>
    [Test]
    public void CommaDecimalIsNotAValidNumber()
    {
        // Invariant culture: "1,5" is not a float with NumberStyles.Float.
        RangeValue r = Of("min=0 max=10 step=1 value=1,5");
        Assert.AreEqual(5, r.Value); // middle of 0..10
    }

    /// <summary>Infinity text is not a valid number.</summary>
    [Test]
    public void InfinityTextIsNotAValidNumber()
    {
        RangeValue r = Of("min=0 max=10 value=Infinity");
        Assert.AreEqual(5, r.Value);
        RangeValue huge = Of("min=0 max=10 value=1e999");
        Assert.AreEqual(5, huge.Value);
    }

    /// <summary>Whitespace around numbers is accepted.</summary>
    [Test]
    public void WhitespaceAroundNumbersIsAccepted()
    {
        RangeValue r = Of("min=\" 2 \" max=\" 8 \" step=\" 2 \" value=\" 6 \"");
        Assert.AreEqual(2, r.Min);
        Assert.AreEqual(8, r.Max);
        Assert.AreEqual(2, r.Step);
        Assert.AreEqual(6, r.Value);
    }

    // --- max < min, equal bounds ---

    [Test]
    public void MaxLessThanMinCollapsesToMin()
    {
        RangeValue r = Of("min=10 max=5 value=7");
        Assert.AreEqual(10, r.Max);
        Assert.AreEqual(10, r.Value);
        Assert.AreEqual(0, r.Fraction);
    }

    /// <summary>Max equals min fraction zero and value fixed.</summary>
    [Test]
    public void MaxEqualsMinFractionZeroAndValueFixed()
    {
        RangeValue r = Of("min=42 max=42 value=100");
        Assert.AreEqual(42, r.Value);
        Assert.AreEqual(0, r.Fraction);
        Assert.AreEqual("42", r.Text);
        Assert.AreEqual(42, r.WithValue(-1000).Value);
        Assert.AreEqual(42, r.StepBy(5).Value);
    }

    // --- Fraction and WithFraction ---

    [Test]
    public void FractionEndpointsAndMiddle()
    {
        RangeValue r = Of("min=0 max=100 step=1 value=0");
        Assert.AreEqual(0, r.Fraction);
        Assert.AreEqual(1, r.WithValue(100).Fraction);
        Assert.AreEqual(0.25, r.WithValue(25).Fraction);
    }

    /// <summary>Fraction asymmetric range.</summary>
    [Test]
    public void FractionAsymmetricRange()
    {
        // min 3, max 10, value 7: (7-3)/7 = 4/7. Swapping min/max would give a different answer.
        RangeValue r = Of("min=3 max=10 step=4 value=10");
        Assert.AreEqual(4.0 / 7.0, r.Fraction, 1e-12);
    }

    /// <summary>With fraction quarter.</summary>
    [Test]
    public void WithFractionQuarter()
    {
        // 0..100, quarter -> 25.
        RangeValue r = Of("min=0 max=100 step=1 value=0");
        Assert.AreEqual(25, r.WithFraction(0.25).Value);
    }

    /// <summary>With fraction respects step snap.</summary>
    [Test]
    public void WithFractionRespectsStepSnap()
    {
        // min 3, max 10, step 4, fraction 1 -> raw 10 -> snap 7.
        RangeValue r = Of("min=3 max=10 step=4 value=3");
        Assert.AreEqual(7, r.WithFraction(1).Value);
    }

    /// <summary>With fraction clamps out of range.</summary>
    [Test]
    public void WithFractionClampsOutOfRange()
    {
        RangeValue r = Of("min=0 max=100 step=1 value=50");
        Assert.AreEqual(0, r.WithFraction(-2).Value);
        Assert.AreEqual(100, r.WithFraction(5).Value);
    }

    /// <summary>With fraction asymmetric.</summary>
    [Test]
    public void WithFractionAsymmetric()
    {
        // min -10, max 30, fraction 0.25 -> -10 + 0.25*40 = 0, on step 5.
        RangeValue r = Of("min=-10 max=30 step=5 value=0");
        Assert.AreEqual(0, r.WithFraction(0.25).Value);
        // fraction 0.5 -> 10.
        Assert.AreEqual(10, r.WithFraction(0.5).Value);
    }

    // --- WithValue and StepBy ---

    [Test]
    public void WithValueSnapsAndClamps()
    {
        RangeValue r = Of("min=0 max=10 step=2 value=0");
        Assert.AreEqual(4, r.WithValue(3).Value); // 3 is a tie between 2 and 4 -> up
        Assert.AreEqual(10, r.WithValue(999).Value);
        Assert.AreEqual(0, r.WithValue(-9).Value);
    }

    /// <summary>With value na n returns unchanged.</summary>
    [Test]
    public void WithValueNaNReturnsUnchanged()
    {
        RangeValue r = Of("min=0 max=10 step=2 value=6");
        RangeValue changed = r.WithValue(double.NaN);
        Assert.AreEqual(6, changed.Value);
        Assert.AreEqual(r.Min, changed.Min);
        Assert.AreEqual(r.Max, changed.Max);
        Assert.AreEqual(r.Step, changed.Step);
    }

    /// <summary>With value infinity clamps.</summary>
    [Test]
    public void WithValueInfinityClamps()
    {
        RangeValue r = Of("min=0 max=10 step=2 value=0");
        Assert.AreEqual(10, r.WithValue(double.PositiveInfinity).Value);
        Assert.AreEqual(0, r.WithValue(double.NegativeInfinity).Value);
    }

    /// <summary>With fraction na n returns unchanged.</summary>
    [Test]
    public void WithFractionNaNReturnsUnchanged()
    {
        RangeValue r = Of("min=0 max=10 step=1 value=7");
        Assert.AreEqual(7, r.WithFraction(double.NaN).Value);
    }

    /// <summary>With fraction infinity clamps.</summary>
    [Test]
    public void WithFractionInfinityClamps()
    {
        RangeValue r = Of("min=0 max=10 step=1 value=5");
        Assert.AreEqual(10, r.WithFraction(double.PositiveInfinity).Value);
        Assert.AreEqual(0, r.WithFraction(double.NegativeInfinity).Value);
    }

    /// <summary>Step by moves whole steps.</summary>
    [Test]
    public void StepByMovesWholeSteps()
    {
        RangeValue r = Of("min=0 max=10 step=2 value=4");
        Assert.AreEqual(8, r.StepBy(2).Value);
        Assert.AreEqual(0, r.StepBy(-2).Value);
        Assert.AreEqual(4, r.StepBy(0).Value);
    }

    /// <summary>Step by stops at ends.</summary>
    [Test]
    public void StepByStopsAtEnds()
    {
        RangeValue r = Of("min=3 max=10 step=4 value=7");
        Assert.AreEqual(7, r.StepBy(100).Value);
        Assert.AreEqual(3, r.StepBy(-100).Value);
        Assert.AreEqual(3, r.StepBy(-1).Value);
    }

    /// <summary>Step by negative range.</summary>
    [Test]
    public void StepByNegativeRange()
    {
        // min -10, step 3, value -7: -1 step -> -10; +2 steps -> -1.
        RangeValue r = Of("min=-10 max=10 step=3 value=-6");
        Assert.AreEqual(-10, r.StepBy(-1).Value);
        Assert.AreEqual(-1, r.StepBy(2).Value);
    }

    /// <summary>Step by decimal does not drift.</summary>
    [Test]
    public void StepByDecimalDoesNotDrift()
    {
        // Ten steps of 0.1 from 0 must land on 1 exactly in text, not 0.9999999.
        RangeValue r = Of("min=0 max=2 step=0.1 value=0");
        RangeValue moved = r;
        for (int i = 0; i < 10; i++) moved = moved.StepBy(1);
        Assert.AreEqual("1", moved.Text);
        Assert.AreEqual(1.0, moved.Value, 1e-12);
    }

    /// <summary>Step by huge count clamps without looping.</summary>
    [Test]
    public void StepByHugeCountClampsWithoutLooping()
    {
        RangeValue r = Of("min=0 max=10 step=1 value=5");
        Assert.AreEqual(10, r.StepBy(int.MaxValue).Value);
        Assert.AreEqual(0, r.StepBy(int.MinValue).Value);
    }

    // --- Ties ---

    [Test]
    public void TieAtHalfStepGoesUp()
    {
        // min 0, step 2: value 3 ties 2 and 4 -> 4.
        RangeValue r = Of("min=0 max=10 step=2 value=3");
        Assert.AreEqual(4, r.Value);
    }

    /// <summary>Tie negative goes up toward max.</summary>
    [Test]
    public void TieNegativeGoesUpTowardMax()
    {
        // min -10, step 2: value -3 ties -4 and -2 -> -2 (up means toward max).
        RangeValue r = Of("min=-10 max=0 step=2 value=-3");
        Assert.AreEqual(-2, r.Value);
    }

    /// <summary>Tie just below half goes down.</summary>
    [Test]
    public void TieJustBelowHalfGoesDown()
    {
        RangeValue r = Of("min=0 max=10 step=2 value=2.999");
        Assert.AreEqual(2, r.Value);
    }

    // --- Huge ranges (1e9) ---

    [Test]
    public void HugeRangeStepsStayExact()
    {
        // min 0, max 1e9, step 250000: value 1e9 sits on a step (4000 steps of 250000).
        RangeValue r = Of("min=0 max=1000000000 step=250000 value=1000000000");
        Assert.AreEqual(1e9, r.Value);
        Assert.AreEqual(1, r.Fraction);
        Assert.AreEqual("1000000000", r.Text);
    }

    /// <summary>Huge range does not use exponent in text.</summary>
    [Test]
    public void HugeRangeDoesNotUseExponentInText()
    {
        RangeValue r = Of("min=0 max=1000000000 step=250000 value=500000000");
        Assert.AreEqual("500000000", r.Text);
        Assert.IsFalse(r.Text.Contains('E', StringComparison.Ordinal));
        Assert.IsFalse(r.Text.Contains('e', StringComparison.Ordinal));
    }

    /// <summary>Huge range one step from min.</summary>
    [Test]
    public void HugeRangeOneStepFromMin()
    {
        RangeValue r = Of("min=0 max=1000000000 step=250000 value=0");
        Assert.AreEqual(250000, r.StepBy(1).Value);
    }

    /// <summary>Huge step beyond range stays at min.</summary>
    [Test]
    public void HugeStepBeyondRangeStaysAtMin()
    {
        RangeValue r = Of("min=0 max=1000000000 step=1e12 value=5");
        Assert.AreEqual(0, r.Value);
    }

    // --- Text formatting ---

    [Test]
    public void TextNegativeZeroIsZero()
    {
        RangeValue r = Of("min=-1 max=1 step=0.1 value=-0.04");
        // -0.04 snaps to 0.0; text must be "0", never "-0".
        Assert.AreEqual("0", r.Text);
    }

    /// <summary>Text strips trailing zeros.</summary>
    [Test]
    public void TextStripsTrailingZeros()
    {
        RangeValue r = Of("min=0 max=10 step=0.5 value=2.5");
        Assert.AreEqual("2.5", r.Text);
        Assert.AreEqual("2", r.WithValue(2).Text);
        Assert.AreEqual("2.75", Of("min=0 max=10 step=0.25 value=2.75").Text);
    }

    /// <summary>Text negative decimal.</summary>
    [Test]
    public void TextNegativeDecimal()
    {
        RangeValue r = Of("min=-10 max=10 step=0.25 value=-2.75");
        Assert.AreEqual("-2.75", r.Text);
    }

    /// <summary>Text small step needs more decimals.</summary>
    [Test]
    public void TextSmallStepNeedsMoreDecimals()
    {
        // step 0.001, value 0.002: needs 3 decimals.
        RangeValue r = Of("min=0 max=1 step=0.001 value=0.002");
        Assert.AreEqual("0.002", r.Text);
    }

    /// <summary>Text min decimals win over step.</summary>
    [Test]
    public void TextMinDecimalsWinOverStep()
    {
        // min 0.03 needs 2 decimals even though step 1 needs none; value 1.03 stays exact.
        RangeValue r = Of("min=0.03 max=10 step=1 value=1.03");
        Assert.AreEqual("1.03", r.Text);
    }

    /// <summary>Text never exponent for tiny values.</summary>
    [Test]
    public void TextNeverExponentForTinyValues()
    {
        RangeValue r = Of("min=0 max=1 step=0.000001 value=0.000002");
        Assert.AreEqual("0.000002", r.Text);
    }

    /// <summary>Text round trip through of.</summary>
    [Test]
    public void TextRoundTripThroughOf()
    {
        // Of(element with Text) must give the same value back.
        RangeValue r = Of("min=0 max=1 step=0.1 value=0.3");
        RangeValue again = Of("min=0 max=1 step=0.1 value=" + r.Text);
        Assert.AreEqual(r.Value, again.Value, 1e-12);
        Assert.AreEqual(r.Text, again.Text);
    }

    /// <summary>Text round trip negative decimal.</summary>
    [Test]
    public void TextRoundTripNegativeDecimal()
    {
        RangeValue r = Of("min=-5 max=5 step=0.05 value=-1.25");
        RangeValue again = Of("min=-5 max=5 step=0.05 value=" + r.Text);
        Assert.AreEqual(r.Value, again.Value, 1e-12);
        Assert.AreEqual("-1.25", again.Text);
    }

    /// <summary>Text round trip step any.</summary>
    [Test]
    public void TextRoundTripStepAny()
    {
        RangeValue r = Of("min=0 max=10 step=any value=3.5");
        RangeValue again = Of("min=0 max=10 step=any value=" + r.Text);
        Assert.AreEqual(r.Value, again.Value, 1e-12);
    }

    // --- Seeded random: always in range and on a step (2000 cases) ---

    [Test]
    public void SeededRandomAlwaysInRangeAndOnStep()
    {
        var rng = new SeededRandom(20261223);
        double[] steps = { 0.01, 0.05, 0.1, 0.25, 0.5, 1, 2, 3, 4, 7, 10, 25, 100, 1000 };
        for (int i = 0; i < 2000; i++)
        {
            double min = -rng.Next(0, 1000) + rng.NextDouble() * 10 - 5;
            double span = rng.NextDouble() * 2000 + 0.001;
            if (rng.Next(0, 50) == 0) span = 1e9 * rng.NextDouble(); // occasional huge span
            double max = min + span;
            double step = steps[rng.Next(steps.Length)];
            double raw = min - span * 0.5 + rng.NextDouble() * span * 2;
            string F(double v) => v.ToString("R", CultureInfo.InvariantCulture);
            RangeValue r = Of($"min={F(min)} max={F(max)} step={F(step)} value={F(raw)}");
            Assert.IsTrue(r.Value >= r.Min - 1e-9 && r.Value <= r.Max + 1e-9,
                $"case {i}: value {r.Value} outside [{r.Min}, {r.Max}]");
            double index = (r.Value - r.Min) / step;
            Assert.IsTrue(Math.Abs(index - Math.Round(index)) < 1e-6,
                $"case {i}: value {r.Value} not on step {step} from {r.Min} (index {index})");
            Assert.IsTrue(r.Fraction >= 0 && r.Fraction <= 1, $"case {i}: fraction {r.Fraction}");
            // Stepping by one must stay in range.
            RangeValue up = r.StepBy(1);
            Assert.IsTrue(up.Value >= r.Min && up.Value <= r.Max,
                $"case {i}: step up left the range");
        }
    }

    /// <summary>Seeded fuzz: random Step Any Stays In Range - never throws and stays bounded.</summary>
    [Test]
    public void SeededRandomStepAnyStaysInRange()
    {
        var rng = new SeededRandom(777);
        for (int i = 0; i < 500; i++)
        {
            double min = rng.Next(-500, 500);
            double max = min + rng.Next(0, 1000);
            string F(double v) => v.ToString("R", CultureInfo.InvariantCulture);
            RangeValue r = Of($"min={F(min)} max={F(max)} step=any value={F(min - 100 + rng.NextDouble() * (max - min + 200))}");
            Assert.IsTrue(r.Value >= r.Min && r.Value <= r.Max, $"case {i}");
            RangeValue moved = r.StepBy(rng.Next(-1000, 1000));
            Assert.IsTrue(moved.Value >= moved.Min && moved.Value <= moved.Max, $"step case {i}");
            Assert.IsFalse(double.IsNaN(moved.Value));
        }
    }

    // --- Resilience: weird inputs never throw and never escape ---

    [Test]
    public void WeirdInputsNeverThrowAndStayFinite()
    {
        string[] attrs =
        {
            "min=NaN max=NaN step=NaN value=NaN",
            "min=1e999 max=-1e999 step=1e999 value=1e999",
            "min=-1e999 max=1e999 step=0.0000001 value=0",
            "min=0 max=1e9 step=1e-9 value=5e8",
            "min=--5 max=++5 step=--1 value=--3",
            "min=0x10 max=0x20 value=0x18",
            "min=. max=.5 step=. value=.",
            "min=1e-999 max=1e999 step=1e-999 value=0",
        };
        foreach (string a in attrs)
        {
            RangeValue r = Of(a);
            Assert.IsFalse(double.IsNaN(r.Min), a);
            Assert.IsFalse(double.IsNaN(r.Max), a);
            Assert.IsFalse(double.IsNaN(r.Value), a);
            Assert.IsTrue(double.IsFinite(r.Min), a);
            Assert.IsTrue(double.IsFinite(r.Max), a);
            Assert.IsTrue(double.IsFinite(r.Value), a);
            Assert.IsTrue(r.Max >= r.Min, a);
            Assert.IsTrue(r.Value >= r.Min && r.Value <= r.Max, a);
            Assert.IsFalse(r.Text.Contains('E', StringComparison.Ordinal), a);
            Assert.IsFalse(r.Text.Contains("NaN", StringComparison.Ordinal), a);
            Assert.IsFalse(r.Text.Contains('∞', StringComparison.Ordinal), a);
            // Operations on a weird range stay sane too.
            RangeValue moved = r.StepBy(3).WithValue(1e9).WithFraction(0.5);
            Assert.IsTrue(double.IsFinite(moved.Value), a);
            Assert.IsTrue(moved.Value >= moved.Min && moved.Value <= moved.Max, a);
        }
    }

    /// <summary>With value extreme values clamp.</summary>
    [Test]
    public void WithValueExtremeValuesClamp()
    {
        RangeValue r = Of("min=-5 max=5 step=1 value=0");
        Assert.AreEqual(5, r.WithValue(1e300).Value);
        Assert.AreEqual(-5, r.WithValue(-1e300).Value);
        Assert.AreEqual(5, r.StepBy(int.MaxValue).Value);
    }

    /// <summary>Load thousands of ranges complete.</summary>
    [Test]
    public void LoadThousandsOfRangesComplete()
    {
        var rng = new SeededRandom(42);
        string F(double v) => v.ToString("R", CultureInfo.InvariantCulture);
        for (int i = 0; i < 5000; i++)
        {
            double min = rng.Next(-1000, 1000);
            double max = min + rng.Next(0, 10000);
            double step = rng.Next(1, 100);
            RangeValue r = Of($"min={F(min)} max={F(max)} step={F(step)} value={F(rng.Next(-2000, 12000))}");
            _ = r.Text;
            _ = r.StepBy(rng.Next(-10, 10)).WithFraction(rng.NextDouble());
        }
        // Completion is the assertion; the loop above must simply finish.
        Assert.Pass();
    }
}
