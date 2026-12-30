using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>@media evaluation: borders, types, keywords, bad input and recovery.</summary>
[TestFixture]
internal class MediaQueryTests
{
    /// <summary>Parses CSS text with a fresh bag.</summary>
    private static Stylesheet Parse(string css, out DiagnosticBag bag)
    {
        bag = new DiagnosticBag();
        return CssParser.Parse(css, "test.css", 1, bag);
    }

    /// <summary>The single rule's media condition (asserts there is exactly one).</summary>
    private static MediaCondition OnlyMedia(string css, out DiagnosticBag bag)
    {
        var sheet = Parse(css, out bag);
        Assert.AreEqual(1, sheet.Rules.Count, css);
        Assert.IsNotNull(sheet.Rules[0].Media, css);
        return sheet.Rules[0].Media;
    }

    /// <summary>Evaluates one @media prelude at a viewport size.</summary>
    private static bool Matches(string prelude, float width, float height)
    {
        var media = OnlyMedia("@media " + prelude + " { p { a: b } }", out _);
        return media.Matches(new MediaEnvironment(width, height));
    }

    /// <summary>True when the bag holds any error-severity diagnostic.</summary>
    private static bool HasError(DiagnosticBag bag)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Severity == DiagnosticSeverity.Error) return true;
        return false;
    }

    /// <summary>First diagnostic mentioning the text in message or hint.</summary>
    private static Diagnostic FindContaining(DiagnosticBag bag, string text)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Message.Contains(text, StringComparison.Ordinal) || bag.Items[i].Hint.Contains(text, StringComparison.Ordinal)) return bag.Items[i];
        return null;
    }

    /// <summary>Min width border values height irrelevant.</summary>
    [Test]
    public void MinWidthBorderValuesHeightIrrelevant()
    {
        var media = OnlyMedia("@media (min-width: 600px) { p { a: b } }", out var bag);
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(600, 1)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(599, 100000)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(100000, 1)));
    }

    /// <summary>Max width border values height irrelevant.</summary>
    [Test]
    public void MaxWidthBorderValuesHeightIrrelevant()
    {
        var media = OnlyMedia("@media (max-width: 800px) { p { a: b } }", out var bag);
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(800, 99999)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(801, 1)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(0, 500)));
    }

    /// <summary>Exact width and height axes are independent.</summary>
    [Test]
    public void ExactWidthAndHeightAxesAreIndependent()
    {
        var media = OnlyMedia("@media (width: 800px) and (height: 600px) { p { a: b } }", out var bag);
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(800, 600)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(800.4f, 600)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(801, 600)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(800, 601)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(600, 800)));
    }

    /// <summary>Screen and min width.</summary>
    [Test]
    public void ScreenAndMinWidth()
    {
        var media = OnlyMedia("@media screen and (min-width: 600px) { p { a: b } }", out var bag);
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(600, 50)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(599, 50)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(600, 100000)));
    }

    /// <summary>Print and unknown type never match.</summary>
    [Test]
    public void PrintAndUnknownTypeNeverMatch()
    {
        Assert.IsFalse(Matches("print", 1000, 1000));
        Assert.IsFalse(Matches("print", 0, 0));
        Assert.IsFalse(Matches("tv", 1000, 1000));
        Assert.IsFalse(Matches("tv", 0, 0));
    }

    /// <summary>Not print and not tv match.</summary>
    [Test]
    public void NotPrintAndNotTvMatch()
    {
        Assert.IsTrue(Matches("not print", 1000, 1000));
        Assert.IsTrue(Matches("not tv", 1000, 1000));
        Assert.IsTrue(Matches("not print", 0, 0));
    }

    /// <summary>Min and max width form a range.</summary>
    [Test]
    public void MinAndMaxWidthFormARange()
    {
        var media = OnlyMedia("@media (min-width: 100px) and (max-width: 200px) { p { a: b } }", out var bag);
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(100, 9000)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(200, 1)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(99, 9000)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(201, 1)));
    }

    /// <summary>Comma list bad member does not block other.</summary>
    [Test]
    public void CommaListBadMemberDoesNotBlockOther()
    {
        var media = OnlyMedia("@media (foo: 1), (min-width: 100px) { p { a: b } }", out var bag);
        Assert.IsTrue(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(150, 1)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(50, 1)));
        Assert.IsTrue(Matches("(min-width: bogus), (max-width: 50px)", 40, 9999));
        Assert.IsFalse(Matches("(min-width: bogus), (max-width: 50px)", 60, 9999));
    }

    /// <summary>Orientation square is portrait.</summary>
    [Test]
    public void OrientationSquareIsPortrait()
    {
        Assert.IsTrue(Matches("(orientation: portrait)", 800, 800));
        Assert.IsFalse(Matches("(orientation: landscape)", 800, 800));
        Assert.IsTrue(Matches("(orientation: landscape)", 801, 800));
        Assert.IsFalse(Matches("(orientation: landscape)", 800, 801));
        Assert.IsTrue(Matches("(orientation: portrait)", 800, 801));
    }

    /// <summary>Hover and pointer defaults and values.</summary>
    [Test]
    public void HoverAndPointerDefaultsAndValues()
    {
        Assert.IsTrue(Matches("(hover)", 123, 456));
        Assert.IsTrue(Matches("(hover: hover)", 123, 456));
        Assert.IsFalse(Matches("(hover: none)", 123, 456));
        Assert.IsTrue(Matches("(pointer)", 123, 456));
        Assert.IsTrue(Matches("(pointer: fine)", 123, 456));
        Assert.IsFalse(Matches("(pointer: coarse)", 123, 456));
        Assert.IsFalse(Matches("(pointer: none)", 123, 456));
        var media = OnlyMedia("@media (hover: maybe) { p { a: b } }", out var bag);
        Assert.IsTrue(HasError(bag));
        Assert.IsFalse(media.Matches(new MediaEnvironment(123, 456)));
    }

    /// <summary>Unitless zero is fine unitless number is bad.</summary>
    [Test]
    public void UnitlessZeroIsFineUnitlessNumberIsBad()
    {
        var ok = OnlyMedia("@media (min-width: 0) { p { a: b } }", out var bagOk);
        Assert.IsFalse(HasError(bagOk));
        Assert.IsTrue(ok.Matches(new MediaEnvironment(0, 0)));
        Assert.IsTrue(Matches("(max-width: 0)", 0, 500));
        Assert.IsFalse(Matches("(max-width: 0)", 1, 500));
        var bad = OnlyMedia("@media (min-width: 600) { p { a: b } }", out var bagBad);
        Assert.IsTrue(HasError(bagBad));
        Assert.IsFalse(bad.Matches(new MediaEnvironment(100000, 1000)));
    }

    /// <summary>Range syntax reported with rewrite hint.</summary>
    [Test]
    public void RangeSyntaxReportedWithRewriteHint()
    {
        var media = OnlyMedia("@media (width >= 600px) { p { a: b } }", out var bag);
        var d = FindContaining(bag, "range syntax");
        Assert.IsNotNull(d);
        StringAssert.Contains("write (min-width: 600px)", d.Hint);
        Assert.IsFalse(media.Matches(new MediaEnvironment(10000, 1000)));
    }

    /// <summary>Not with invalid feature never matches.</summary>
    [Test]
    public void NotWithInvalidFeatureNeverMatches()
    {
        var media = OnlyMedia("@media not (foo: 1) { p { a: b } }", out var bag);
        Assert.IsTrue(HasError(bag));
        Assert.IsFalse(media.Matches(new MediaEnvironment(0, 0)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(1000, 1000)));
        Assert.IsFalse(Matches("not (min-width: bogus)", 1000, 1000));
        Assert.IsFalse(Matches("(foo: 1)", 1000, 1000));
        var d = FindContaining(bag, "unknown @media feature (foo)");
        Assert.IsNotNull(d);
        StringAssert.Contains("min-width", d.Hint);
        StringAssert.Contains("hover", d.Hint);
    }

    /// <summary>Nested media needs both.</summary>
    [Test]
    public void NestedMediaNeedsBoth()
    {
        var sheet = Parse("@media (min-width: 500px) { @media (max-width: 900px) { p { a: b } } }", out var bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        var media = sheet.Rules[0].Media;
        Assert.IsFalse(HasError(bag));
        Assert.IsTrue(media.Matches(new MediaEnvironment(700, 400)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(400, 400)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(1000, 400)));
    }

    /// <summary>Em and rem are16 CSS px.</summary>
    [Test]
    public void EmAndRemAre16CssPx()
    {
        Assert.IsTrue(Matches("(min-width: 10em)", 160, 1));
        Assert.IsFalse(Matches("(min-width: 10em)", 159, 99999));
        Assert.IsTrue(Matches("(max-width: 10rem)", 160, 99999));
        Assert.IsFalse(Matches("(max-width: 10rem)", 161, 1));
    }

    /// <summary>Bad keyword value reported with allowed values.</summary>
    [Test]
    public void BadKeywordValueReportedWithAllowedValues()
    {
        var media = OnlyMedia("@media (orientation: diagonal) { p { a: b } }", out var bag);
        var d = FindContaining(bag, "unknown @media feature");
        Assert.IsNull(d);
        var bad = FindContaining(bag, "bad @media value \"diagonal\" for (orientation)");
        Assert.IsNotNull(bad);
        StringAssert.Contains("use landscape or portrait", bad.Hint);
        Assert.IsFalse(media.Matches(new MediaEnvironment(2000, 100)));
        Assert.IsFalse(Matches("(prefers-reduced-motion: reduce)", 1000, 800));
        Assert.IsTrue(Matches("(prefers-reduced-motion: no-preference)", 1000, 800));
    }

    /// <summary>Negative infinite and na n lengths are bad.</summary>
    [Test]
    public void NegativeInfiniteAndNaNLengthsAreBad()
    {
        var neg = OnlyMedia("@media (min-width: -5px) { p { a: b } }", out var bagNeg);
        Assert.IsTrue(HasError(bagNeg));
        Assert.IsFalse(neg.Matches(new MediaEnvironment(0, 0)));
        var huge = OnlyMedia("@media (min-width: 1e999px) { p { a: b } }", out var bagHuge);
        Assert.IsTrue(HasError(bagHuge));
        Assert.IsFalse(huge.Matches(new MediaEnvironment(1e9f, 1e9f)));
        var nan = OnlyMedia("@media (min-width: NaNpx) { p { a: b } }", out var bagNan);
        Assert.IsTrue(HasError(bagNan));
        Assert.IsFalse(nan.Matches(new MediaEnvironment(1e9f, 1e9f)));
    }

    /// <summary>Valueless width and height always true ranges need a value.</summary>
    [Test]
    public void ValuelessWidthAndHeightAlwaysTrueRangesNeedAValue()
    {
        Assert.IsTrue(Matches("(width)", 1, 99999));
        Assert.IsTrue(Matches("(width)", 99999, 1));
        Assert.IsTrue(Matches("(height)", 99999, 1));
        Assert.IsTrue(Matches("(height)", 1, 99999));
        var minW = OnlyMedia("@media (min-width) { p { a: b } }", out var bagMin);
        Assert.IsTrue(HasError(bagMin));
        Assert.IsFalse(minW.Matches(new MediaEnvironment(100000, 1)));
        var maxH = OnlyMedia("@media (max-height) { p { a: b } }", out var bagMax);
        Assert.IsTrue(HasError(bagMax));
        Assert.IsFalse(maxH.Matches(new MediaEnvironment(1, 100000)));
    }

    /// <summary>Feature error is reported at the opening bracket.</summary>
    [Test]
    public void FeatureErrorIsReportedAtTheOpeningBracket()
    {
        Parse("@media (foo: 1) { p { a: b } }", out var bag);
        var d = FindContaining(bag, "unknown @media feature (foo)");
        Assert.IsNotNull(d);
        Assert.AreEqual(1, d.Line);
        // The prelude starts after "@media", so its '(' sits at scanner column 2.
        Assert.AreEqual(2, d.Column);
    }

    /// <summary>Seeded fuzz: random Preludes Never Throw - never throws and stays bounded.</summary>
    [Test]
    public void FuzzRandomPreludesNeverThrow()
    {
        string[] tokens =
        {
            "screen", "print", "tv", "not", "only", "and", ",", "(", ")", ":", "min-width", "max-width", "width",
            "height", "min-height", "max-height", "orientation", "hover", "pointer", "prefers-reduced-motion",
            "landscape", "portrait", "reduce", "no-preference", "fine", "coarse", "none", "600px", "0", "0px",
            "-5px", "1e999", "NaN", "Infinity", "10em", "2rem", ">=", "<", "foo", "600", "bogus", "",
        };
        float[] sizes = { 0f, -1f, 1f, 599f, 600f, 100000f, 1e9f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        var rng = new SeededRandom(20261223);
        var sb = new StringBuilder();
        for (int i = 0; i < 2000; i++)
        {
            sb.Clear();
            sb.Append("@media ");
            int count = rng.Next(1, 14);
            for (int t = 0; t < count; t++)
            {
                sb.Append(tokens[rng.Next(tokens.Length)]);
                sb.Append(' ');
            }
            sb.Append("{ p { a: b } }");
            var bag = new DiagnosticBag();
            var sheet = CssParser.Parse(sb.ToString(), "fuzz.css", 1, bag);
            Assert.IsNotNull(sheet);
            float w = sizes[rng.Next(sizes.Length)];
            float h = sizes[rng.Next(sizes.Length)];
            for (int r = 0; r < sheet.Rules.Count; r++) sheet.Rules[r].Media?.Matches(new MediaEnvironment(w, h));
        }
    }

    /// <summary>Load thousands of media rules completes.</summary>
    [Test]
    public void LoadThousandsOfMediaRulesCompletes()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 4000; i++)
        {
            if (i % 3 == 0) sb.Append("@media (min-width: 600px) { p { a: b } }\n");
            else if (i % 3 == 1) sb.Append("@media screen and (max-width: 900px), (orientation: landscape) { p { a: b } }\n");
            else sb.Append("@media (hover: none) { p { a: b } }\n");
        }
        var sheet = Parse(sb.ToString(), out var bag);
        Assert.AreEqual(4000, sheet.Rules.Count);
        Assert.AreEqual(0, bag.Items.Count);
        Assert.IsTrue(sheet.Rules[0].Media.Matches(new MediaEnvironment(600, 100)));
        Assert.IsFalse(sheet.Rules[0].Media.Matches(new MediaEnvironment(599, 100)));
        Assert.IsTrue(sheet.Rules[1].Media.Matches(new MediaEnvironment(500, 100)));
        Assert.IsFalse(sheet.Rules[2].Media.Matches(new MediaEnvironment(1000, 100)));
    }

    /// <summary>Reduced motion follows the player.</summary>
    [Test]
    public void ReducedMotionFollowsThePlayer()
    {
        var reduce = OnlyMedia("@media (prefers-reduced-motion: reduce) { a { color: red } }", out _);
        var feature = OnlyMedia("@media (prefers-reduced-motion) { a { color: red } }", out _);
        var normal = OnlyMedia("@media (prefers-reduced-motion: no-preference) { a { color: red } }", out _);
        var calm = new MediaEnvironment(800, 600, ReducedMotion: true);
        var usual = new MediaEnvironment(800, 600);
        Assert.IsTrue(reduce.Matches(calm) && feature.Matches(calm) && normal.Matches(usual));
        Assert.IsFalse(reduce.Matches(usual) || feature.Matches(usual) || normal.Matches(calm));
    }
}
