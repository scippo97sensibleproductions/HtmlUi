using System;
using System.Collections.Generic;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Formatting;

[TestFixture]
internal class InlineFormattingTests
{
    private const float Tol = 0.02f;
    private LayoutContext context;
    private FakeBoxLayout boxes;

    /// <summary>Set up.</summary>
    [SetUp]
    public void SetUp()
    {
        context = TestBoxes.Context();
        boxes = new FakeBoxLayout(context);
    }

    /// <summary>Txt.</summary>
    private static LayoutBox Txt(string text) => TestBoxes.Text(text);

    /// <summary>Br.</summary>
    private static LayoutBox Br()
    {
        var box = new LayoutBox
        {
            Kind = BoxKind.Element,
            Element = new Document().CreateElement("br"),
            Style = new ComputedStyle { Display = Display.Inline },
            Display = Display.Inline,
        };
        return box;
    }

    /// <summary>Span.</summary>
    private static LayoutBox Span(Action<ComputedStyle> style, params LayoutBox[] children)
        => TestBoxes.Box(Display.Inline, style, children);

    /// <summary>Block.</summary>
    private static LayoutBox Block(Action<ComputedStyle> style, params LayoutBox[] children)
        => TestBoxes.Box(Display.Block, style, children);

    /// <summary>Atomic.</summary>
    private static LayoutBox Atomic(float width, float height, Action<ComputedStyle> style = null)
    {
        var box = TestBoxes.Box(Display.InlineBlock, s =>
        {
            s.Width = Length.FromPx(width);
            s.Height = Length.FromPx(height);
            style?.Invoke(s);
        });
        return box;
    }

    /// <summary>W.</summary>
    private float W(ComputedStyle style, string text, float extraWordSpacing = 0f)
        => InlineFont.Of(style, context).Shape(text, 0, text.Length, style, extraWordSpacing).Width;

    /// <summary>Run.</summary>
    private ContentResult Run(LayoutBox container, float width, float height = float.NaN)
    {
        boxes.ResolveEdges(container, width);
        return new InlineFormatting().LayoutContent(container, new ContentSpace(width, height), boxes);
    }

    /// <summary>Wraps at space and trailing space does not fit.</summary>
    [Test]
    public void WrapsAtSpaceAndTrailingSpaceDoesNotFit()
    {
        var container = Block(null, Txt("aa bb cc"));
        float w = W(container.Style, "aa bb") + 0.5f;
        var result = Run(container, w);
        var frags = container.Fragments;
        Assert.That(frags.Count, Is.EqualTo(2));
        Assert.That(frags[0].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(frags[0].Width, Is.EqualTo(W(container.Style, "aa bb")).Within(Tol));
        Assert.That(frags[1].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(frags[1].Width, Is.EqualTo(W(container.Style, "cc")).Within(Tol));
        var font = InlineFont.Of(container.Style, context);
        Assert.That(result.Height, Is.EqualTo(font.LineHeight * 2f).Within(Tol));
        var second = Block(null, Txt("cc bb aa"));
        Run(second, w);
        Assert.That(second.Fragments.Count, Is.EqualTo(2));
        Assert.That(second.Fragments[0].Width, Is.EqualTo(W(second.Style, "cc bb")).Within(Tol));
    }

    /// <summary>Word longer than line overflows alone.</summary>
    [Test]
    public void WordLongerThanLineOverflowsAlone()
    {
        var container = Block(null, Txt("aaaaaa bb"));
        float w = W(container.Style, "bb") + 0.5f;
        var result = Run(container, w);
        Assert.That(container.Fragments.Count, Is.EqualTo(2));
        Assert.That(container.Fragments[0].Width, Is.EqualTo(W(container.Style, "aaaaaa")).Within(Tol));
        Assert.That(container.Fragments[0].Width, Is.GreaterThan(w));
        Assert.That(container.Fragments[1].Width, Is.EqualTo(W(container.Style, "bb")).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(InlineFont.Of(container.Style, context).LineHeight * 2f).Within(Tol));
    }

    /// <summary>Bold in middle of word does not allow break.</summary>
    [Test]
    public void BoldInMiddleOfWordDoesNotAllowBreak()
    {
        var span = Span(null, Txt("bb"));
        var container = Block(null, Txt("aa"), span, Txt("cc dd"));
        float word = W(container.Style, "aabbcc");
        float w = word + 0.5f; // fits the whole word, not "cc dd" on same line via a break inside the word
        var result = Run(container, w);
        Assert.That(container.Fragments.Count + span.Fragments.Count, Is.EqualTo(4));
        Assert.That(result.Height, Is.EqualTo(InlineFont.Of(container.Style, context).LineHeight * 2f).Within(Tol));
        Assert.That(span.Fragments.Count, Is.EqualTo(1));
        Assert.That(span.X, Is.EqualTo(W(container.Style, "aa")).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Break inside span union and padding edges.</summary>
    [Test]
    public void BreakInsideSpanUnionAndPaddingEdges()
    {
        var span = Span(s =>
        {
            s.Padding = new Edges<Length>(Length.FromPx(2f), Length.FromPx(9f), Length.FromPx(3f), Length.FromPx(7f));
            s.Margin = new Edges<Length>(Length.FromPx(1f), Length.FromPx(4f), Length.FromPx(5f), Length.FromPx(6f));
        }, Txt("aa bb"));
        var container = Block(null, span);
        float firstLineText = W(span.Style, "aa");
        float width = 6f + 7f + firstLineText + 0.5f; // margin-left + padding-left + "aa" fits; " bb" wraps
        var result = Run(container, width);
        Assert.That(span.Fragments.Count, Is.EqualTo(2), "span splits into two fragments");
        Assert.That(span.X, Is.EqualTo(0f).Within(Tol));
        float line1Right = 6f + 7f + W(span.Style, "aa");
        float line2Right = W(span.Style, "bb") + 9f; // end padding in, end margin out (background area)
        Assert.That(span.X + span.Width, Is.EqualTo(Math.Max(line1Right, line2Right)).Within(Tol));
        Assert.That(span.Fragments[1].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(13f).Within(Tol)); // margin 6 + padding 7, relative to union left (line 2 at 0)
        Assert.That(result.Height, Is.EqualTo(InlineFont.Of(container.Style, context).LineHeight * 2f).Within(Tol));
    }

    /// <summary>Text align right and center.</summary>
    [Test]
    public void TextAlignRightAndCenter()
    {
        float textW = W(new ComputedStyle(), "aa");
        float width = textW + 20f;
        var right = Block(s => s.TextAlign = TextAlign.Right, Txt("aa"));
        Run(right, width);
        Assert.That(right.Fragments[0].X, Is.EqualTo(20f).Within(Tol));

        var center = Block(s => s.TextAlign = TextAlign.Center, Txt("aa"));
        Run(center, width);
        Assert.That(center.Fragments[0].X, Is.EqualTo(10f).Within(Tol));

        float w2 = textW + 21f;
        var right2 = Block(s => s.TextAlign = TextAlign.Right, Txt("aa"));
        Run(right2, w2);
        Assert.That(right2.Fragments[0].X, Is.EqualTo(21f).Within(Tol));
        var center2 = Block(s => s.TextAlign = TextAlign.Center, Txt("aa"));
        Run(center2, w2);
        Assert.That(center2.Fragments[0].X, Is.EqualTo(10.5f).Within(Tol));
    }

    /// <summary>Justify stretches spaces only not last line.</summary>
    [Test]
    public void JustifyStretchesSpacesOnlyNotLastLine()
    {
        var container = Block(s => s.TextAlign = TextAlign.Justify, Txt("aa bb cc"));
        float wAaBb = W(container.Style, "aa bb");
        float width = wAaBb + 10f;
        var result = Run(container, width);
        Assert.That(container.Fragments.Count, Is.EqualTo(2));
        float free = width - wAaBb;
        Assert.That(container.Fragments[0].Width, Is.EqualTo(width).Within(Tol));
        Assert.That(container.Fragments[0].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(container.Fragments[1].Width, Is.EqualTo(W(container.Style, "cc")).Within(Tol));
        Assert.That(container.Fragments[1].X, Is.EqualTo(0f).Within(Tol));
        var span = Span(null, Txt("bb"));
        var nested = Block(s => s.TextAlign = TextAlign.Justify, Txt("aa "), span, Txt(" cc"));
        Run(nested, width);
        float plainLine = W(nested.Style, "aa ") + W(span.Style, "bb");
        float extra = width - plainLine;
        Assert.That(span.Fragments.Count, Is.EqualTo(1));
        Assert.That(span.X, Is.EqualTo(W(nested.Style, "aa ") + extra).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Two brs give empty line with full height.</summary>
    [Test]
    public void TwoBrsGiveEmptyLineWithFullHeight()
    {
        var container = Block(null, Txt("a"), Br(), Br(), Txt("b"));
        var font = InlineFont.Of(container.Style, context);
        var result = Run(container, 1000f);
        Assert.That(result.Height, Is.EqualTo(font.LineHeight * 3f).Within(Tol));
        Assert.That(container.Fragments.Count, Is.EqualTo(2));
        Assert.That(container.Fragments[1].BaselineY - container.Fragments[0].BaselineY,
            Is.EqualTo(font.LineHeight * 2f).Within(Tol));
    }

    /// <summary>Br at end gives no extra line.</summary>
    [Test]
    public void BrAtEndGivesNoExtraLine()
    {
        var container = Block(null, Txt("a"), Br());
        var font = InlineFont.Of(container.Style, context);
        var result = Run(container, 1000f);
        Assert.That(result.Height, Is.EqualTo(font.LineHeight).Within(Tol));
        Assert.That(container.Fragments.Count, Is.EqualTo(1));
    }

    /// <summary>White space modes.</summary>
    [Test]
    public void WhiteSpaceModes()
    {
        var nowrap = Block(s => s.WhiteSpace = WhiteSpace.NoWrap, Txt("aa bb cc"));
        float w = W(nowrap.Style, "aa") + 1f;
        var r1 = Run(nowrap, w);
        Assert.That(r1.Height, Is.EqualTo(InlineFont.Of(nowrap.Style, context).LineHeight).Within(Tol));

        var pre = Block(s => s.WhiteSpace = WhiteSpace.Pre, Txt("a  b\nc"));
        var r2 = Run(pre, 1000f);
        Assert.That(r2.Height, Is.EqualTo(InlineFont.Of(pre.Style, context).LineHeight * 2f).Within(Tol));
        Assert.That(pre.Fragments[0].Width, Is.EqualTo(W(pre.Style, "a  b")).Within(Tol));

        var wrap = Block(s => s.WhiteSpace = WhiteSpace.PreWrap, Txt("aa bb\ncc dd"));
        float ww = W(wrap.Style, "aa bb") + 0.5f;
        var r3 = Run(wrap, ww);
        Assert.That(r3.Height, Is.EqualTo(InlineFont.Of(wrap.Style, context).LineHeight * 2f).Within(Tol));

        var preLine = Block(s => s.WhiteSpace = WhiteSpace.PreLine, Txt("aa   bb\ncc"));
        var r4 = Run(preLine, 1000f);
        Assert.That(r4.Height, Is.EqualTo(InlineFont.Of(preLine.Style, context).LineHeight * 2f).Within(Tol));
        Assert.That(preLine.Fragments[0].Width, Is.EqualTo(W(preLine.Style, "aa bb")).Within(Tol));
    }

    /// <summary>Collapsing spaces across element borders.</summary>
    [Test]
    public void CollapsingSpacesAcrossElementBorders()
    {
        var span = Span(null, Txt(" b"));
        var container = Block(null, Txt("a "), span);
        Run(container, 1000f);
        Assert.That(span.Fragments.Count, Is.EqualTo(1));
        Assert.That(span.X, Is.EqualTo(W(container.Style, "a ")).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(span.Fragments[0].Width, Is.EqualTo(W(span.Style, "b")).Within(Tol));
    }

    /// <summary>Ellipsis when overflow hidden nowrap.</summary>
    [Test]
    public void EllipsisWhenOverflowHiddenNowrap()
    {
        var container = Block(s =>
        {
            s.WhiteSpace = WhiteSpace.NoWrap;
            s.OverflowX = Overflow.Hidden;
            s.TextOverflow = TextOverflow.Ellipsis;
        }, Txt("abcdefghij"));
        float e = W(container.Style, "…");
        float width = W(container.Style, "abcd") + e + 0.5f;
        Run(container, width);
        Assert.That(container.Fragments.Count, Is.GreaterThanOrEqualTo(2));
        var last = container.Fragments[container.Fragments.Count - 1];
        Assert.That(last.X + last.Width, Is.LessThanOrEqualTo(width + Tol));
        Assert.That(last.Width, Is.EqualTo(e).Within(Tol));
        var fits = Block(s =>
        {
            s.WhiteSpace = WhiteSpace.NoWrap;
            s.OverflowX = Overflow.Hidden;
            s.TextOverflow = TextOverflow.Ellipsis;
        }, Txt("ab"));
        Run(fits, 1000f);
        Assert.That(fits.Fragments.Count, Is.EqualTo(1));
        Assert.That(fits.Fragments[0].Width, Is.EqualTo(W(fits.Style, "ab")).Within(Tol));
    }

    /// <summary>Line height centres text.</summary>
    [Test]
    public void LineHeightCentresText()
    {
        var container = Block(s => { s.FontSize = 16f; s.SpecifiedLineHeight = new LineHeight(40f, null); }, Txt("aa"));
        var font = InlineFont.Of(container.Style, context);
        var result = Run(container, 1000f);
        Assert.That(result.Height, Is.EqualTo(40f).Within(Tol));
        float expectedBaseline = font.Ascent + (40f - font.Ascent - font.Descent) / 2f;
        Assert.That(container.Fragments[0].BaselineY, Is.EqualTo(expectedBaseline).Within(Tol));
        Assert.That(container.Fragments[0].Top, Is.EqualTo(expectedBaseline - font.Ascent).Within(Tol));
    }

    /// <summary>Larger font in span raises line.</summary>
    [Test]
    public void LargerFontInSpanRaisesLine()
    {
        var span = Span(s => s.FontSize = 32f, Txt("b"));
        var container = Block(null, Txt("a"), span);
        var plain = InlineFont.Of(container.Style, context);
        var big = InlineFont.Of(span.Style, context);
        var result = Run(container, 1000f);
        float expected = Math.Max(plain.Above, big.Above) + Math.Max(plain.Below, big.Below);
        Assert.That(result.Height, Is.EqualTo(expected).Within(Tol));
        Assert.That(span.Fragments[0].BaselineY - container.Fragments[0].BaselineY, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Inline block on baseline between words.</summary>
    [Test]
    public void InlineBlockOnBaselineBetweenWords()
    {
        var atomic = Atomic(30f, 50f);
        var container = Block(null, Txt("aa "), atomic, Txt(" bb"));
        var font = InlineFont.Of(container.Style, context);
        var result = Run(container, 1000f, 0f);
        float before = W(container.Style, "aa ");
        Assert.That(atomic.X, Is.EqualTo(before).Within(Tol));
        float marginHeight = 50f; // no vertical margins on this atomic
        float above = Math.Max(font.Above, marginHeight);
        Assert.That(atomic.Y, Is.EqualTo(Math.Max(0f, font.Above - marginHeight)).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(Math.Max(font.LineHeight, marginHeight + font.Below)).Within(Tol));
        Assert.That(atomic.Height, Is.EqualTo(marginHeight).Within(Tol));
        Assert.That(container.Fragments[1].X, Is.EqualTo(before + 30f).Within(Tol));
    }

    /// <summary>Two inline blocks that do not fit wrap.</summary>
    [Test]
    public void TwoInlineBlocksThatDoNotFitWrap()
    {
        var a = Atomic(30f, 20f);
        var b = Atomic(30f, 20f);
        var container = Block(null, a, b);
        var result = Run(container, 45f, 0f);
        Assert.That(a.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(b.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(b.Y, Is.GreaterThan(a.Y));
        Assert.That(result.Height, Is.GreaterThan(20f));
    }

    /// <summary>Vertical align middle top bottom with inline block.</summary>
    [Test]
    public void VerticalAlignMiddleTopBottomWithInlineBlock()
    {
        foreach (var (align, mode) in new[]
        {
            (VerticalAlign.Middle, "middle"), (VerticalAlign.Top, "top"), (VerticalAlign.Bottom, "bottom")
        })
        {
            var atomic = Atomic(20f, 40f, s => s.VerticalAlign = align);
            var container = Block(s => s.FontSize = 32f, Txt("x "), atomic);
            var font = InlineFont.Of(container.Style, context);
            var result = Run(container, 1000f, 0f);
            if (align == VerticalAlign.Top)
                Assert.That(atomic.Y, Is.EqualTo(0f).Within(Tol), mode);
            else if (align == VerticalAlign.Bottom)
                Assert.That(atomic.Y + 40f, Is.EqualTo(result.Height).Within(Tol), mode);
            else
            {
                float marginHeight = 40f; // no vertical margins on this atomic
                float centre = -(font.XHeight / 2f);
                float relTop = centre - marginHeight / 2f, relBottom = centre + marginHeight / 2f;
                float above = Math.Max(font.Above, -relTop);
                float below = Math.Max(font.Below, relBottom);
                Assert.That(result.Height, Is.EqualTo(above + below).Within(Tol), mode);
                Assert.That(atomic.Y, Is.EqualTo(above + relTop).Within(Tol), mode);
            }
            Assert.That(result.Height, Is.GreaterThanOrEqualTo(40f).Within(Tol), mode);
        }
    }

    /// <summary>Container padding and border shift everything.</summary>
    [Test]
    public void ContainerPaddingAndBorderShiftEverything()
    {
        var container = Block(s =>
        {
            s.Padding = new Edges<Length>(Length.FromPx(3f), Length.FromPx(5f), Length.FromPx(7f), Length.FromPx(11f));
            s.BorderWidth = new Edges<float>(2f, 4f, 6f, 13f);
        }, Txt("aa"));
        var font = InlineFont.Of(container.Style, context);
        var result = Run(container, 1000f);
        Assert.That(container.Fragments[0].X, Is.EqualTo(24f).Within(Tol)); // 13+11
        Assert.That(container.Fragments[0].BaselineY, Is.EqualTo(5f + font.Above).Within(Tol)); // top 2+3
        Assert.That(result.Height, Is.EqualTo(font.LineHeight).Within(Tol));
    }

    /// <summary>Absolute child gets pen as static position.</summary>
    [Test]
    public void AbsoluteChildGetsPenAsStaticPosition()
    {
        var ghost = TestBoxes.Box(Display.Block, s => s.Position = Position.Absolute);
        var container = Block(null, Txt("aa "), ghost, Txt("bb"));
        Run(container, 1000f);
        Assert.That(ghost.StaticX, Is.EqualTo(W(container.Style, "aa ")).Within(Tol));
        Assert.That(ghost.StaticY, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Measure content min max and forced breaks.</summary>
    [Test]
    public void MeasureContentMinMaxAndForcedBreaks()
    {
        var container = Block(null, Txt("aa bbbb cc"));
        var range = new InlineFormatting().MeasureContent(container, boxes);
        Assert.That(range.Min, Is.EqualTo(W(container.Style, "bbbb")).Within(Tol));
        Assert.That(range.Max, Is.EqualTo(W(container.Style, "aa bbbb cc")).Within(Tol));

        var forced = Block(s => s.WhiteSpace = WhiteSpace.PreLine, Txt("aa\nbbbb cc"));
        var r2 = new InlineFormatting().MeasureContent(forced, boxes);
        Assert.That(r2.Max, Is.EqualTo(W(forced.Style, "bbbb cc")).Within(Tol));
        Assert.That(r2.Min, Is.EqualTo(W(forced.Style, "bbbb")).Within(Tol));
    }

    /// <summary>Letter spacing widens text.</summary>
    [Test]
    public void LetterSpacingWidensText()
    {
        var spaced = Block(s => s.LetterSpacing = 5f, Txt("ab"));
        Run(spaced, 1000f);
        float plain = W(new ComputedStyle(), "ab");
        Assert.That(spaced.Fragments[0].Width, Is.EqualTo(plain + 10f).Within(Tol));
        Assert.That(spaced.Fragments[0].Width, Is.GreaterThan(plain));
    }

    /// <summary>No fonts registered no exception finite height.</summary>
    [Test]
    public void NoFontsRegisteredNoExceptionFiniteHeight()
    {
        var emptyContext = new LayoutContext { Fonts = new FontLibrary(), ViewportWidth = 800f, ViewportHeight = 600f };
        var emptyBoxes = new FakeBoxLayout(emptyContext);
        var container = Block(null, Txt("aa bb"));
        emptyBoxes.ResolveEdges(container, 100f);
        ContentResult result = default;
        Assert.DoesNotThrow(() => result = new InlineFormatting().LayoutContent(container, new ContentSpace(100f, float.NaN), emptyBoxes));
        Assert.That(float.IsFinite(result.Height));
        Assert.That(result.Height, Is.GreaterThanOrEqualTo(0f));
    }

    /// <summary>Empty text and only spaces height zero.</summary>
    [Test]
    public void EmptyTextAndOnlySpacesHeightZero()
    {
        var empty = Block(null, Txt(""));
        var r1 = Run(empty, 100f);
        Assert.That(r1.Height, Is.EqualTo(0f).Within(Tol));

        var spaces = Block(null, Txt("   "));
        var r2 = Run(spaces, 100f);
        Assert.That(r2.Height, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Huge input completes.</summary>
    [Test]
    public void HugeInputCompletes()
    {
        var big = new string('a', 100000);
        var container = Block(null, Txt(big));
        ContentResult result = default;
        Assert.DoesNotThrow(() => result = Run(container, 500f));
        Assert.That(float.IsFinite(result.Height));

        var children = new List<LayoutBox>();
        for (int i = 0; i < 5000; i++) children.Add(Span(null, Txt("x")));
        var many = Block(null, children.ToArray());
        Assert.DoesNotThrow(() => result = Run(many, 500f));
        Assert.That(float.IsFinite(result.Height));
    }

    /// <summary>Width zero and na n finite.</summary>
    [Test]
    public void WidthZeroAndNaNFinite()
    {
        foreach (float w in new[] { 0f, float.NaN })
        {
            var container = Block(null, Txt("aa bb"));
            ContentResult result = default;
            Assert.DoesNotThrow(() => result = Run(container, w), $"width {w}");
            Assert.That(float.IsFinite(result.Height), $"width {w}");
            foreach (var f in container.Fragments)
                Assert.That(float.IsFinite(f.X) && float.IsFinite(f.BaselineY), $"width {w}");
        }
    }

    /// <summary>Seeded fuzz: completes Finite - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzCompletesFinite()
    {
        var rng = new SeededRandom(12345);
        for (int trial = 0; trial < 200; trial++)
        {
            var children = new List<LayoutBox>();
            for (int i = 0, n = rng.Next(1, 6); i < n; i++)
            {
                int len = rng.Next(0, 10);
                var chars = new char[len];
                for (int j = 0; j < len; j++) chars[j] = rng.Next(3) == 0 ? ' ' : (char)('a' + rng.Next(3));
                children.Add(rng.Next(2) == 0 ? Span(null, Txt(new string(chars))) : Txt(new string(chars)));
            }
            var container = Block(s =>
            {
                s.TextAlign = (TextAlign)rng.Next(4);
                s.WhiteSpace = (WhiteSpace)rng.Next(5);
            }, children.ToArray());
            float width = rng.Next(4) switch { 0 => 0f, 1 => float.NaN, 2 => (float)(rng.NextDouble() * 200), _ => 1e9f };
            ContentResult result = default;
            Assert.DoesNotThrow(() => result = Run(container, width), $"trial {trial}");
            Assert.That(float.IsFinite(result.Height), $"trial {trial}");
        }
    }

    /// <summary>Load thousands of spans completes.</summary>
    [Test]
    public void LoadThousandsOfSpansCompletes()
    {
        var children = new List<LayoutBox>();
        for (int i = 0; i < 5000; i++) children.Add(Span(null, Txt("x ")));
        var container = Block(null, children.ToArray());
        ContentResult result = default;
        Assert.DoesNotThrow(() => result = Run(container, 800f));
        Assert.That(float.IsFinite(result.Height));
        Assert.That(result.Height, Is.GreaterThan(0f));
    }
}
