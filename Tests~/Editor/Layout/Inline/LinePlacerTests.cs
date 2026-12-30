using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Inline;

/// <summary>Left-to-right placement of one line's items through the pen, with hand-computed gaps.</summary>
[TestFixture]
internal class LinePlacerTests
{
    private const float Tol = 0.01f;

    /// <summary>E.</summary>
    private static Edges<float> E(float top, float right, float bottom, float left) => new(top, right, bottom, left);

    private static LayoutBox El(Display display, LayoutBox[] children, Action<ComputedStyle> style = null,
        Edges<float> margin = default, Edges<float> padding = default, Edges<float> border = default)
    {
        var computed = new ComputedStyle { Display = display };
        style?.Invoke(computed);
        var box = new LayoutBox { Kind = BoxKind.Element, Style = computed, Display = display, Margin = margin, Padding = padding, Border = border };
        foreach (var child in children)
        {
            child.Parent = box;
            if (child.Kind == BoxKind.Text) { child.Element = box.Element; child.Style = computed; }
            box.ChildList.Add(child);
        }
        return box;
    }

    private static LayoutBox Tx(string text) => new() { Kind = BoxKind.Text, Style = new ComputedStyle(), Text = text };

    private static LayoutBox Span(LayoutBox[] children, Edges<float> margin = default, Edges<float> padding = default,
        Edges<float> border = default, Action<ComputedStyle> style = null)
        => El(Display.Inline, children, style, margin, padding, border);

    private static LayoutBox Container(LayoutBox[] children, Edges<float> padding = default, Edges<float> border = default,
        Action<ComputedStyle> style = null)
        => El(Display.Block, children, style, default, padding, border);

    /// <summary>Walks a container subtree into items and the joined text.</summary>
    private static (LayoutBox Container, InlineContent Content) Build(LayoutBox container, Func<LayoutBox, float> atomicWidth = null)
    {
        var items = new List<InlineItem>();
        var chars = new List<char>();
        void Walk(LayoutBox box)
        {
            foreach (var child in box.Children)
            {
                if (child.Kind == BoxKind.Text)
                {
                    string t = child.Text ?? string.Empty;
                    int start = chars.Count;
                    chars.AddRange(t);
                    items.Add(new InlineItem(InlineItemKind.Text, child, start, t.Length));
                }
                else if (child.Display == Display.InlineBlock || child.Display == Display.InlineFlex)
                {
                    int start = chars.Count;
                    chars.Add('\uFFFC');
                    items.Add(new InlineItem(InlineItemKind.Atomic, child, start, 1));
                }
                else if (child.Style?.Position is Position.Absolute or Position.Fixed)
                {
                    items.Add(new InlineItem(InlineItemKind.OutOfFlow, child, chars.Count, 0));
                }
                else
                {
                    items.Add(new InlineItem(InlineItemKind.Open, child, chars.Count, 0));
                    Walk(child);
                    items.Add(new InlineItem(InlineItemKind.Close, child, chars.Count, 0));
                }
            }
        }
        Walk(container);
        var content = new InlineContent(new string(chars.ToArray()), items.ToArray());
        return (container, content);
    }

    private sealed class Harness
    {
        /// <summary>Fragment areas collected by the harness.</summary>
        public InlineBoxBounds Areas = new();
        public readonly LineVerticals Verticals;
        public readonly InlineWidths Widths;
        public readonly LayoutContext Context;
        public InlineContent Content;

        /// <summary>Harness.</summary>
        public Harness(LayoutContext context, Dictionary<LayoutBox, float> verticalMap, InlineWidths widths)
        {
            Context = context;
            Widths = widths;
            Verticals = new LineVerticals(0f, 0f, verticalMap);
        }

        /// <summary>Place.</summary>
        public void Place(LayoutBox container, List<InlineItem> items, LineAlignment alignment, float top, InlineLine line = default)
        {
            new LinePlacer(Content, Widths, container, Context, Areas).Place(line, items, Verticals, alignment, top);
        }
    }

    private static Harness Run(LayoutBox container, LayoutContext context, Dictionary<LayoutBox, float> verticalMap,
        Func<LayoutBox, float> atomicWidth = null, LineAlignment alignment = default, float top = 0f, InlineLine line = default)
    {
        var (_, content) = Build(container);
        var widths = new InlineWidths(content, context, atomicWidth ?? (_ => 0f));
        var harness = new Harness(context, verticalMap, widths) { Content = content };
        harness.Place(container, new List<InlineItem>(content.Items), alignment, top, line);
        return harness;
    }

    /// <summary>Width.</summary>
    private static float Width(LayoutContext context, string text, float extra = 0f, ComputedStyle style = null)
    {
        style ??= new ComputedStyle();
        return InlineFont.Of(style, context).Shape(text, 0, text.Length, style, extra).Width;
    }

    /// <summary>Text at container padding border.</summary>
    [Test]
    public void TextAtContainerPaddingBorder()
    {
        var context = TestBoxes.Context();
        var textBox = Tx("ab");
        var container = Container(new[] { textBox }, padding: E(3f, 5f, 7f, 11f), border: E(2f, 4f, 6f, 13f));
        var font = InlineFont.Of(container.Style, context);
        var map = new Dictionary<LayoutBox, float> { [container] = 17f };
        var h = Run(container, context, map, top: 20f);

        Assert.AreEqual(1, container.Fragments.Count);
        var f = container.Fragments[0];
        Assert.AreEqual(24f, f.X, Tol);
        Assert.AreEqual(37f, f.BaselineY, Tol);
        Assert.AreEqual(37f - font.Ascent, f.Top, Tol);
        Assert.AreEqual(font.Ascent + font.Descent, f.Height, Tol);
        Assert.AreEqual(Width(context, "ab"), f.Width, Tol);
        Assert.AreEqual(0, textBox.Fragments.Count);
    }

    /// <summary>Two texts and span area excludes margin.</summary>
    [Test]
    public void TwoTextsAndSpanAreaExcludesMargin()
    {
        var context = TestBoxes.Context();
        var spanText = Tx("b");
        var span = Span(new[] { spanText }, margin: E(1f, 2f, 3f, 4f), padding: E(5f, 6f, 7f, 8f), border: E(9f, 10f, 11f, 12f));
        var container = Container(new LayoutBox[] { Tx("a"), span, Tx("c") });
        var widths = new InlineWidths(Build(container).Content, context, _ => 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 10f, [span] = 14f };
        var h = Run(container, context, map);

        float wa = widths.Of(0, 1);
        float wb = widths.Of(1, 2);
        Assert.AreEqual(0f, container.Fragments[0].X, Tol);
        Assert.AreEqual(wa + 4f + 12f + 8f, span.Fragments[0].X, Tol);
        Assert.AreEqual(wa + 4f + 12f + 8f + wb + 6f + 10f + 2f, container.Fragments[1].X, Tol);

        var area = h.Areas.AreaOf(span).Value;
        Assert.AreEqual(wa + 4f, area.Left, Tol);
        Assert.AreEqual(wa + 4f + 12f + 8f + wb + 6f + 10f, area.Right, Tol);
        var font = InlineFont.Of(span.Style, context);
        Assert.AreEqual(14f - font.Ascent - 5f - 9f, area.Top, Tol);
        Assert.AreEqual(14f + font.Descent + 7f + 11f, area.Bottom, Tol);
    }

    /// <summary>Span over two lines.</summary>
    [Test]
    public void SpanOverTwoLines()
    {
        var context = TestBoxes.Context();
        var innerText = Tx("hello");
        var span = Span(new[] { innerText }, margin: E(1f, 2f, 3f, 4f), padding: E(5f, 6f, 7f, 8f), border: E(9f, 10f, 11f, 12f));
        var container = Container(new[] { span });
        var (_, content) = Build(container);
        var widths = new InlineWidths(content, context, _ => 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 10f, [span] = 20f };
        var h = new Harness(context, map, widths) { Content = content };

        var line1 = new List<InlineItem>()
        {
            new(InlineItemKind.Open, span, 0, 0),
            new(InlineItemKind.Text, innerText, 0, 2),
        };
        h.Areas = new InlineBoxBounds();
        h.Place(container, line1, default, 0f);
        var a1 = h.Areas.AreaOf(span).Value;
        float start1 = 4f;
        float end1 = 4f + 12f + 8f + widths.Of(0, 2);
        Assert.AreEqual(start1, a1.Left, Tol);
        Assert.AreEqual(end1, a1.Right, Tol);

        var line2 = new List<InlineItem>()
        {
            new(InlineItemKind.Text, innerText, 2, 3),
            new(InlineItemKind.Close, span, 5, 0),
        };
        h.Areas = new InlineBoxBounds();
        h.Place(container, line2, default, 30f);
        var a2 = h.Areas.AreaOf(span).Value;
        Assert.AreEqual(0f, a2.Left, Tol);
        Assert.AreEqual(widths.Of(2, 5) + 6f + 10f, a2.Right, Tol);
        Assert.AreEqual(30f + 20f, span.Fragments[span.Fragments.Count - 1].BaselineY, Tol);
    }

    /// <summary>Nested still open at line start.</summary>
    [Test]
    public void NestedStillOpenAtLineStart()
    {
        var context = TestBoxes.Context();
        var innerText = Tx("xyz");
        var inner = Span(new[] { innerText }, margin: E(0f, 3f, 0f, 4f), padding: E(5f, 6f, 7f, 8f), border: E(9f, 10f, 11f, 12f));
        var outer = Span(new[] { inner }, margin: E(1f, 2f, 3f, 4f), padding: E(13f, 14f, 15f, 16f), border: E(17f, 18f, 19f, 20f));
        var container = Container(new[] { outer });
        var (_, content) = Build(container);
        var widths = new InlineWidths(content, context, _ => 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 10f, [outer] = 11f, [inner] = 22f };
        var h = new Harness(context, map, widths) { Content = content };

        var line = new List<InlineItem>()
        {
            new(InlineItemKind.Text, innerText, 0, 3),
            new(InlineItemKind.Close, inner, 3, 0),
            new(InlineItemKind.Close, outer, 3, 0),
        };
        h.Place(container, line, default, 0f);

        float w = widths.Of(0, 3);
        Assert.AreEqual(0f, h.Areas.AreaOf(inner).Value.Left, Tol);
        Assert.AreEqual(0f, h.Areas.AreaOf(outer).Value.Left, Tol);
        Assert.AreEqual(w + 6f + 10f, h.Areas.AreaOf(inner).Value.Right, Tol);
        Assert.AreEqual(w + 6f + 10f + 3f + 14f + 18f, h.Areas.AreaOf(outer).Value.Right, Tol);
        Assert.AreEqual(22f, inner.Fragments[0].BaselineY, Tol);
    }

    /// <summary>Image with margins between texts.</summary>
    [Test]
    public void ImageWithMarginsBetweenTexts()
    {
        var context = TestBoxes.Context();
        var img = El(Display.InlineBlock, Array.Empty<LayoutBox>(), margin: E(2f, 3f, 4f, 5f));
        img.Width = 30f;
        img.Height = 40f;
        var container = Container(new LayoutBox[] { Tx("a"), img, Tx("b") });
        var widths = new InlineWidths(Build(container).Content, context, box => box == img ? 38f : 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 10f, [img] = 15f };
        var h = Run(container, context, map, box => box == img ? 38f : 0f, top: 100f);

        float wa = widths.Of(0, 1);
        Assert.AreEqual(wa + 5f, img.X, Tol);
        Assert.AreEqual(100f + 15f + 2f, img.Y, Tol);
        Assert.AreEqual(wa + 38f, container.Fragments[1].X, Tol);
    }

    /// <summary>Right center and justified spaces.</summary>
    [Test]
    public void RightCenterAndJustifiedSpaces()
    {
        var context = TestBoxes.Context();
        var alignRight = new LineAlignment(40f, 0f);
        var c1 = Container(new[] { Tx("ab") });
        Run(c1, context, new Dictionary<LayoutBox, float> { [c1] = 9f }, alignment: alignRight);
        Assert.AreEqual(40f, c1.Fragments[0].X, Tol);

        var c2 = Container(new[] { Tx("ab") });
        Run(c2, context, new Dictionary<LayoutBox, float> { [c2] = 9f }, alignment: new LineAlignment(25f, 0f));
        Assert.AreEqual(25f, c2.Fragments[0].X, Tol);

        var justified = new LineAlignment(0f, 5f);
        var head = Tx("a b ");
        var tail = Tx("c");
        var container = Container(new LayoutBox[] { head, tail });
        var (_, content) = Build(container);
        var widths = new InlineWidths(content, context, _ => 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 12f };
        var h = new Harness(context, map, widths) { Content = content };
        h.Place(container, new List<InlineItem>(content.Items), justified, 0f);

        var plain = InlineFont.Of(container.Style, context).Shape("a b ", 0, 4, container.Style, 0f).Width;
        var stretched = InlineFont.Of(container.Style, context).Shape("a b ", 0, 4, container.Style, 5f).Width;
        Assert.AreEqual(plain + 2f * 5f, stretched, Tol);
        Assert.AreEqual(stretched, container.Fragments[0].Width, Tol);
        Assert.AreEqual(widths.Of(0, 4) + 2f * 5f, container.Fragments[1].X, Tol);
    }

    /// <summary>Out of flow static position mid line.</summary>
    [Test]
    public void OutOfFlowStaticPositionMidLine()
    {
        var context = TestBoxes.Context();
        var ghost = El(Display.Inline, Array.Empty<LayoutBox>(), style: s => s.Position = Position.Absolute);
        var container = Container(new LayoutBox[] { Tx("ab"), ghost, Tx("c") });
        var map = new Dictionary<LayoutBox, float> { [container] = 10f };
        var h = Run(container, context, map, top: 50f);

        var widths = h.Widths;
        Assert.AreEqual(widths.Of(0, 2), ghost.StaticX, Tol);
        Assert.AreEqual(50f, ghost.StaticY, Tol);
        Assert.AreEqual(widths.Of(0, 2), container.Fragments[1].X, Tol);
    }

    /// <summary>Ellipsis fragment position owner style.</summary>
    [Test]
    public void EllipsisFragmentPositionOwnerStyle()
    {
        var context = TestBoxes.Context();
        var textBox = Tx("hello");
        var span = Span(new[] { textBox });
        var container = Container(new[] { span });
        var (_, content) = Build(container);
        var widths = new InlineWidths(content, context, _ => 0f);
        var map = new Dictionary<LayoutBox, float> { [container] = 8f, [span] = 13f };
        var h = new Harness(context, map, widths) { Content = content };

        var line = new InlineLine(default, default, 0f, false) { Ellipsis = textBox };
        var items = new List<InlineItem>()
        {
            new(InlineItemKind.Open, span, 0, 0),
            new(InlineItemKind.Text, textBox, 0, 5),
        };
        h.Place(container, items, default, 0f, line);

        float w = widths.Of(0, 5);
        Assert.AreEqual(2, span.Fragments.Count);
        var e = span.Fragments[1];
        Assert.AreEqual(w, e.X, Tol);
        Assert.AreEqual(13f, e.BaselineY, Tol);
        Assert.AreEqual(span.Style, e.Style);
        Assert.AreEqual(span.Element, e.Element);
        Assert.AreEqual(Width(context, EllipsisCutter.Ellipsis), e.Width, Tol);
        Assert.AreEqual(w + e.Width, h.Areas.AreaOf(span).Value.Right, Tol);
    }

    /// <summary>Fragments go to owner not text box.</summary>
    [Test]
    public void FragmentsGoToOwnerNotTextBox()
    {
        var context = TestBoxes.Context();
        var textBox = Tx("hi");
        var span = Span(new[] { textBox });
        var container = Container(new[] { span });
        var map = new Dictionary<LayoutBox, float> { [container] = 10f, [span] = 19f };
        Run(container, context, map);
        Assert.AreEqual(1, span.Fragments.Count);
        Assert.AreEqual(0, textBox.Fragments.Count);
        Assert.AreEqual(19f, span.Fragments[0].BaselineY, Tol);
    }

    /// <summary>Context without fonts moves pen only.</summary>
    [Test]
    public void ContextWithoutFontsMovesPenOnly()
    {
        var empty = new LayoutContext { Fonts = new FontLibrary(), ViewportWidth = 800f, ViewportHeight = 600f };
        var container = Container(new LayoutBox[] { Tx("ab"), Tx("c") });
        var map = new Dictionary<LayoutBox, float> { [container] = 10f };
        Assert.DoesNotThrow(() => Run(container, empty, map));
        Assert.AreEqual(0, container.Fragments.Count);
    }

    /// <summary>Negative and huge sizes stay finite.</summary>
    [Test]
    public void NegativeAndHugeSizesStayFinite()
    {
        var context = TestBoxes.Context();
        var textBox = Tx("a");
        var span = Span(new[] { textBox }, margin: E(float.NaN, 1e9f, -5f, float.PositiveInfinity),
            padding: E(-3f, 2f, 4f, 5f), border: E(6f, -7f, 8f, 9f));
        var container = Container(new[] { span }, padding: E(10f, 11f, 12f, 13f), border: E(14f, 15f, 16f, 17f));
        var map = new Dictionary<LayoutBox, float> { [container] = float.NaN, [span] = 1e9f };
        var h = Run(container, context, map, top: float.NaN, alignment: new LineAlignment(float.NaN, float.NaN));

        foreach (var f in container.Fragments) Assert.IsTrue(float.IsFinite(f.X) && float.IsFinite(f.BaselineY));
        var area = h.Areas.AreaOf(span).Value;
        Assert.IsTrue(float.IsFinite(area.Left) && float.IsFinite(area.Top) && float.IsFinite(area.Right) && float.IsFinite(area.Bottom));
        Assert.IsTrue(float.IsFinite(span.Fragments[0].X));
    }

    /// <summary>Seeded fuzz: completes - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzCompletes()
    {
        var context = TestBoxes.Context();
        var rng = new SeededRandom(12345);
        for (int trial = 0; trial < 200; trial++)
        {
            int spans = rng.Next(0, 5);
            var children = new List<LayoutBox>();
            for (int s = 0; s < spans; s++)
            {
                int len = rng.Next(0, 8);
                var chars = new char[len];
                for (int i = 0; i < len; i++) chars[i] = rng.Next(2) == 0 ? 'a' : ' ';
                var span = Span(new[] { Tx(new string(chars)) },
                    margin: E(rng.Next(-5, 6), rng.Next(-5, 6), rng.Next(-5, 6), rng.Next(-5, 6)),
                    padding: E(rng.Next(0, 6), rng.Next(0, 6), rng.Next(0, 6), rng.Next(0, 6)),
                    border: E(rng.Next(0, 6), rng.Next(0, 6), rng.Next(0, 6), rng.Next(0, 6)));
                children.Add(span);
            }
            var container = Container(children.ToArray());
            var map = new Dictionary<LayoutBox, float>();
            map[container] = rng.Next(-20, 40);
            foreach (var c in children) map[c] = rng.Next(-20, 60);
            var alignment = new LineAlignment(rng.Next(-10, 50), rng.Next(-5, 10));
            Assert.DoesNotThrow(() => Run(container, context, map, alignment: alignment, top: rng.Next(-10, 50)));
            foreach (var f in container.Fragments)
                Assert.IsTrue(float.IsFinite(f.X) && float.IsFinite(f.BaselineY));
        }
    }

    /// <summary>Load thousands of items.</summary>
    [Test]
    public void LoadThousandsOfItems()
    {
        var context = TestBoxes.Context();
        const int count = 3000;
        var children = new LayoutBox[count];
        for (int i = 0; i < count; i++)
        {
            var span = Span(new[] { Tx("x") }, padding: E(1f, 2f, 3f, 4f), border: E(1f, 1f, 1f, 1f));
            children[i] = span;
        }
        var container = Container(children);
        var map = new Dictionary<LayoutBox, float> { [container] = 10f };
        foreach (var c in children) map[c] = 12f;
        var h = Run(container, context, map);
        foreach (var c in children) Assert.IsNotNull(h.Areas.AreaOf(c));
        float lastX = 0f;
        for (int i = 0; i < count; i++)
        {
            float x = children[i].Fragments[0].X;
            Assert.IsTrue(x >= lastX);
            lastX = x;
        }
    }
}
