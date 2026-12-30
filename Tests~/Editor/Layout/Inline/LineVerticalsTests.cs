using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Inline;

/// <summary>Heights and vertical-align offsets of one line, checked against InlineFont by hand.</summary>
internal sealed class LineVerticalsTests
{
    /// <summary>Empty baseline map: no box has a baseline.</summary>
    private static readonly Dictionary<LayoutBox, float> NoBaselines = new();
    private LayoutContext context;
    private InlineFont plain;

    /// <summary>Set up.</summary>
    [SetUp]
    public void SetUp()
    {
        context = TestBoxes.Context();
        plain = InlineFont.Of(Style(), context);
    }

    /// <summary>Style.</summary>
    private static ComputedStyle Style(Action<ComputedStyle> tweak = null)
    {
        var style = new ComputedStyle { Display = Display.Block };
        tweak?.Invoke(style);
        return style;
    }

    /// <summary>Box.</summary>
    private static LayoutBox Box(Action<ComputedStyle> tweak, params LayoutBox[] children)
        => TestBoxes.Box(Display.Block, tweak, children);

    /// <summary>Text in.</summary>
    private static LayoutBox TextIn(string text) => TestBoxes.Text(text);

    /// <summary>Attach.</summary>
    private static void Attach(LayoutBox parent, params LayoutBox[] children)
    {
        foreach (LayoutBox child in children)
        {
            child.Parent = parent;
            if (child.Kind == BoxKind.Text) { child.Element = parent.Element; child.Style = parent.Style; }
            parent.ChildList.Add(child);
        }
    }

    /// <summary>Text item.</summary>
    private static InlineItem TextItem(LayoutBox textBox) => new(InlineItemKind.Text, textBox, 0, textBox.Text.Length);

    /// <summary>Plain text height is line height.</summary>
    [Test]
    public void PlainTextHeightIsLineHeight()
    {
        var text = TextIn("abc");
        var container = Box(null, text);
        var result = LineVerticals.Compute(container, [TextItem(text)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(plain.Above).Within(0.01f));
        Assert.That(result.Of(container), Is.EqualTo(plain.Above).Within(0.01f));
    }

    /// <summary>Short line height grows around baseline.</summary>
    [Test]
    public void ShortLineHeightGrowsAroundBaseline()
    {
        var text = TextIn("abc");
        var container = Box(s => s.SpecifiedLineHeight = new LineHeight(10f, null), text);
        var font = InlineFont.Of(container.Style, context);
        var result = LineVerticals.Compute(container, [TextItem(text)], context, NoBaselines);
        float expectedAbove = Math.Max(font.Above, font.Ascent + (font.LineHeight - font.Ascent - font.Descent) / 2f);
        float expectedBelow = font.LineHeight - expectedAbove;
        Assert.That(result.Baseline, Is.EqualTo(expectedAbove).Within(0.01f));
        Assert.That(result.Height, Is.EqualTo(expectedAbove + expectedBelow).Within(0.01f));
        Assert.That(result.Of(container), Is.EqualTo(expectedAbove).Within(0.01f));
    }

    /// <summary>Tall line height splits half above half below.</summary>
    [Test]
    public void TallLineHeightSplitsHalfAboveHalfBelow()
    {
        var text = TextIn("abc");
        var container = Box(s => s.SpecifiedLineHeight = new LineHeight(40f, null), text);
        var font = InlineFont.Of(container.Style, context);
        var result = LineVerticals.Compute(container, [TextItem(text)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(40f).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(font.Above).Within(0.01f));
        Assert.That(font.Below, Is.EqualTo(40f - font.Above).Within(0.01f));
    }

    /// <summary>Bigger nested span grows both sides.</summary>
    [Test]
    public void BiggerNestedSpanGrowsBothSides()
    {
        var small = TextIn("a");
        var big = TextIn("b");
        var span = Box(s => { s.Display = Display.Inline; s.FontSize = 32f; }, big);
        var container = Box(null, small, span);
        var bigFont = InlineFont.Of(span.Style, context);
        var result = LineVerticals.Compute(container, [TextItem(small), TextItem(big)], context, NoBaselines);
        float above = Math.Max(plain.Above, bigFont.Above);
        float below = Math.Max(plain.Below, bigFont.Below);
        Assert.That(result.Baseline, Is.EqualTo(above).Within(0.01f));
        Assert.That(result.Height, Is.EqualTo(above + below).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(above).Within(0.01f));
        Assert.That(result.Of(container), Is.EqualTo(above).Within(0.01f));
    }

    /// <summary>Smaller nested span changes nothing.</summary>
    [Test]
    public void SmallerNestedSpanChangesNothing()
    {
        var small = TextIn("a");
        var tiny = TextIn("b");
        var span = Box(s => { s.Display = Display.Inline; s.FontSize = 8f; }, tiny);
        var container = Box(null, small, span);
        var result = LineVerticals.Compute(container, [TextItem(small), TextItem(tiny)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(plain.Above).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(plain.Above).Within(0.01f));
    }

    /// <summary>Atomic.</summary>
    private static LayoutBox Atomic(float width, float height, Action<ComputedStyle> tweak = null)
    {
        var box = TestBoxes.Box(Display.InlineBlock, s =>
        {
            s.Width = Length.FromPx(width);
            s.Height = Length.FromPx(height);
            tweak?.Invoke(s);
        });
        box.Width = width;
        box.Height = height;
        return box;
    }

    /// <summary>Atomic on baseline its bottom edge baseline.</summary>
    [Test]
    public void AtomicOnBaselineItsBottomEdgeBaseline()
    {
        var image = Atomic(20f, 50f);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var baselines = new Dictionary<LayoutBox, float> { [image] = 50f };
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, baselines);
        Assert.That(result.Height, Is.EqualTo(50f + plain.Below).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(50f).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Atomic with margins and inner baseline.</summary>
    [Test]
    public void AtomicWithMarginsAndInnerBaseline()
    {
        var image = Atomic(20f, 30f);
        image.Margin = new Edges<float>(5f, 2f, 3f, 2f);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var baselines = new Dictionary<LayoutBox, float> { [image] = 5f + 20f };
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, baselines);
        float above = Math.Max(plain.Above, 25f);
        float below = Math.Max(plain.Below, 38f - 25f);
        Assert.That(result.Baseline, Is.EqualTo(above).Within(0.01f));
        Assert.That(result.Height, Is.EqualTo(above + below).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(above - 25f).Within(0.01f));
    }

    /// <summary>Atomic middle centres on x height.</summary>
    [Test]
    public void AtomicMiddleCentresOnXHeight()
    {
        var image = Atomic(20f, 40f, s => s.VerticalAlign = VerticalAlign.Middle);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, NoBaselines);
        float middleY = -plain.XHeight / 2f;
        float imageTop = middleY - 20f;
        float above = -Math.Min(-plain.Above, imageTop);
        float below = Math.Max(plain.Below, imageTop + 40f);
        Assert.That(result.Height, Is.EqualTo(above + below).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(above).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(imageTop + above).Within(0.01f));
    }

    /// <summary>Atomic top pins to line top.</summary>
    [Test]
    public void AtomicTopPinsToLineTop()
    {
        var image = Atomic(20f, 40f, s => s.VerticalAlign = VerticalAlign.Top);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(Math.Max(plain.LineHeight, 40f)).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Atomic bottom pins to line bottom.</summary>
    [Test]
    public void AtomicBottomPinsToLineBottom()
    {
        var image = Atomic(20f, 40f, s => s.VerticalAlign = VerticalAlign.Bottom);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, NoBaselines);
        float height = Math.Max(plain.LineHeight, 40f);
        Assert.That(result.Height, Is.EqualTo(height).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(height - 40f).Within(0.01f));
    }

    /// <summary>Tall top grows downwards.</summary>
    [Test]
    public void TallTopGrowsDownwards()
    {
        var image = Atomic(20f, 80f, s => s.VerticalAlign = VerticalAlign.Top);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(80f).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(plain.Above).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Tall bottom grows upwards.</summary>
    [Test]
    public void TallBottomGrowsUpwards()
    {
        var image = Atomic(20f, 80f, s => s.VerticalAlign = VerticalAlign.Bottom);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(80f).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(80f - plain.Below).Within(0.01f));
        Assert.That(result.Of(image), Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Span with top containing bigger text.</summary>
    [Test]
    public void SpanWithTopContainingBiggerText()
    {
        var text = TextIn("a");
        var big = TextIn("b");
        var span = Box(s => { s.Display = Display.Inline; s.VerticalAlign = VerticalAlign.Top; s.FontSize = 32f; }, big);
        var container = Box(null, text, span);
        var bigFont = InlineFont.Of(span.Style, context);
        float groupHeight = bigFont.Above + bigFont.Below;
        var result = LineVerticals.Compute(container, [TextItem(text), TextItem(big)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(Math.Max(plain.LineHeight, groupHeight)).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(plain.Above).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(bigFont.Above).Within(0.01f));
    }

    /// <summary>Middle span centres on x height.</summary>
    [Test]
    public void MiddleSpanCentresOnXHeight()
    {
        var text = TextIn("a");
        var inner = TextIn("b");
        var span = Box(s => { s.Display = Display.Inline; s.VerticalAlign = VerticalAlign.Middle; s.FontSize = 32f; }, inner);
        var container = Box(null, text, span);
        var spanFont = InlineFont.Of(span.Style, context);
        float middleY = -plain.XHeight / 2f;
        float spanOffset = middleY - (spanFont.Below - spanFont.Above) / 2f;
        float top = Math.Min(-plain.Above, spanOffset - spanFont.Above);
        float bottom = Math.Max(plain.Below, spanOffset + spanFont.Below);
        float above = -top;
        var result = LineVerticals.Compute(container, [TextItem(text), TextItem(inner)], context, NoBaselines);
        Assert.That(result.Baseline, Is.EqualTo(above).Within(0.01f));
        Assert.That(result.Height, Is.EqualTo(above + bottom).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(spanOffset + above).Within(0.01f));
    }

    /// <summary>Empty items strut alone.</summary>
    [Test]
    public void EmptyItemsStrutAlone()
    {
        var container = Box(null);
        var result = LineVerticals.Compute(container, [], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Baseline, Is.EqualTo(plain.Above).Within(0.01f));
        Assert.That(result.Of(container), Is.EqualTo(plain.Above).Within(0.01f));
    }

    /// <summary>Span without text but with padding counts.</summary>
    [Test]
    public void SpanWithoutTextButWithPaddingCounts()
    {
        var span = Box(s =>
        {
            s.Display = Display.Inline;
            s.Padding = new Edges<Length>(Length.FromPx(4f), Length.FromPx(6f), Length.FromPx(4f), Length.FromPx(6f));
        });
        span.Padding = new Edges<float>(4f, 6f, 4f, 6f);
        var text = TextIn("x");
        var container = Box(null, text, span);
        var items = new List<InlineItem>
        {
            new(InlineItemKind.Open, span, 0),
            TextItem(text),
            new(InlineItemKind.Close, span, 1),
        };
        var result = LineVerticals.Compute(container, items, context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(plain.Above).Within(0.01f));
    }

    /// <summary>Span without text and without edges does not count.</summary>
    [Test]
    public void SpanWithoutTextAndWithoutEdgesDoesNotCount()
    {
        var span = Box(s => { s.Display = Display.Inline; s.FontSize = 32f; });
        var text = TextIn("x");
        var container = Box(null, text, span);
        var items = new List<InlineItem>
        {
            new(InlineItemKind.Open, span, 0),
            TextItem(text),
            new(InlineItemKind.Close, span, 1),
        };
        var result = LineVerticals.Compute(container, items, context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Of(span), Is.EqualTo(result.Baseline).Within(0.01f));
    }

    /// <summary>Break with br places owner.</summary>
    [Test]
    public void BreakWithBrPlacesOwner()
    {
        var br = new LayoutBox { Kind = BoxKind.Element, Style = Style(s => s.Display = Display.Inline), Display = Display.Inline };
        var text = TextIn("x");
        var container = Box(null, text, br);
        var items = new List<InlineItem> { TextItem(text), new(InlineItemKind.Break, br, 1) };
        var result = LineVerticals.Compute(container, items, context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
        Assert.That(result.Of(br), Is.EqualTo(plain.Above).Within(0.01f));
    }

    /// <summary>Break on text box places its owner.</summary>
    [Test]
    public void BreakOnTextBoxPlacesItsOwner()
    {
        var text = TextIn("x");
        var span = Box(s => { s.Display = Display.Inline; s.FontSize = 32f; }, text);
        var container = Box(null, span);
        var items = new List<InlineItem> { TextItem(text), new(InlineItemKind.Break, text, 1) };
        var bigFont = InlineFont.Of(span.Style, context);
        var result = LineVerticals.Compute(container, items, context, NoBaselines);
        float height = bigFont.Above + bigFont.Below;
        Assert.That(result.Height, Is.EqualTo(Math.Max(plain.LineHeight, height)).Within(0.01f));
    }

    /// <summary>Unplaced box returns baseline.</summary>
    [Test]
    public void UnplacedBoxReturnsBaseline()
    {
        var container = Box(null, TextIn("x"));
        var stranger = Box(null);
        var result = LineVerticals.Compute(container, [TextItem(container.Children[0])], context, NoBaselines);
        Assert.That(result.Of(stranger), Is.EqualTo(result.Baseline).Within(0.01f));
    }

    /// <summary>Extreme sizes never throw.</summary>
    [Test]
    public void ExtremeSizesNeverThrow()
    {
        var image = Atomic(1e9f, 1e9f);
        image.Margin = new Edges<float>(-1e9f, 0f, float.NaN, float.PositiveInfinity);
        var text = TextIn("x");
        var container = Box(null, text, image);
        var baselines = new Dictionary<LayoutBox, float> { [image] = float.NaN };
        var result = LineVerticals.Compute(container, [TextItem(text), new InlineItem(InlineItemKind.Atomic, image, 1, 1)], context, baselines);
        Assert.That(result.Height, Is.Not.Null.And.Not.NaN.And.GreaterThan(0f));
        Assert.That(result.Baseline, Is.Not.Null.And.Not.NaN);
        Assert.That(result.Of(image), Is.Not.Null.And.Not.NaN);
    }

    /// <summary>Whitespace only line still has strut.</summary>
    [Test]
    public void WhitespaceOnlyLineStillHasStrut()
    {
        var text = TextIn("   ");
        var container = Box(null, text);
        var result = LineVerticals.Compute(container, [TextItem(text)], context, NoBaselines);
        Assert.That(result.Height, Is.EqualTo(plain.LineHeight).Within(0.01f));
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        var random = new SeededRandom(12345);
        for (int trial = 0; trial < 200; trial++)
        {
            var text = TextIn("abc");
            var span = Box(s =>
            {
                s.Display = Display.Inline;
                s.FontSize = (float)random.NextDouble() * 64f;
                s.VerticalAlign = (VerticalAlign)random.Next(4);
            }, TextIn("d"));
            var image = Atomic((float)random.NextDouble() * 200f, (float)random.NextDouble() * 200f,
                s => s.VerticalAlign = (VerticalAlign)random.Next(4));
            image.Margin = new Edges<float>(
                (float)random.NextDouble() * 20f - 10f, 0f, (float)random.NextDouble() * 20f - 10f, 0f);
            var container = Box(null, text, span, image);
            var baselines = new Dictionary<LayoutBox, float> { [image] = (float)random.NextDouble() * 200f - 50f };
            var items = new List<InlineItem>
            {
                TextItem(text),
                TextItem(span.Children[0]),
                new(InlineItemKind.Atomic, image, 0, 1),
            };
            var result = LineVerticals.Compute(container, items, context, baselines);
            Assert.That(result.Height, Is.Not.Null.And.Not.NaN.And.GreaterThanOrEqualTo(0f), $"trial {trial}");
            Assert.That(result.Baseline, Is.Not.Null.And.Not.NaN, $"trial {trial}");
            Assert.That(result.Of(span), Is.Not.Null.And.Not.NaN, $"trial {trial}");
            Assert.That(result.Of(image), Is.Not.Null.And.Not.NaN, $"trial {trial}");
        }
    }

    /// <summary>Load many boxes completes.</summary>
    [Test]
    public void LoadManyBoxesCompletes()
    {
        var container = Box(null);
        var items = new List<InlineItem>();
        for (int i = 0; i < 2000; i++)
        {
            var inner = TextIn("x");
            var span = Box(s => { s.Display = Display.Inline; s.FontSize = 24f; }, inner);
            Attach(container, span);
            items.Add(new InlineItem(InlineItemKind.Text, inner, 0, 1));
        }
        var result = LineVerticals.Compute(container, items, context, NoBaselines);
        Assert.That(result.Height, Is.Not.Null.And.Not.NaN.And.GreaterThan(0f));
    }
}
