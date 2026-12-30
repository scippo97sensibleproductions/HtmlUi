using System;
using System.IO;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Inline;

[TestFixture]
internal class InlineBoxBoundsTests
{
    private const float Tol = 0.01f;

    /// <summary>Test boxes context.</summary>
    private readonly LayoutContext context = TestBoxes.Context();

    /// <summary>Text width.</summary>
    private float TextWidth(string text)
        => InlineFont.Of(new ComputedStyle(), context).Shape(text, 0, text.Length, new ComputedStyle()).Width;

    /// <summary>Fragment.</summary>
    private static void Fragment(LayoutBox box, float x, float top, float baseline)
        => box.FragmentList.Add(new TextFragment { Shaped = new ShapedText(), Style = new ComputedStyle(), X = x, Top = top, BaselineY = baseline, Width = 10f, Height = 5f });

    /// <summary>Absolute x.</summary>
    private static float AbsoluteX(LayoutBox box)
    {
        float x = box.X;
        for (LayoutBox parent = box.Parent; parent is not null; parent = parent.Parent) x += parent.X;
        return x;
    }

    /// <summary>Absolute y.</summary>
    private static float AbsoluteY(LayoutBox box)
    {
        float y = box.Y;
        for (LayoutBox parent = box.Parent; parent is not null; parent = parent.Parent) y += parent.Y;
        return y;
    }

    /// <summary>One span with fragment.</summary>
    [Test]
    public void OneSpanWithFragment()
    {
        float width = TextWidth("Hello");
        LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("Hello"));
        Fragment(span, 32f, 14f, 26f);
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);
        span.X = 31f; span.Y = 13f; span.Width = 99f; span.Height = 99f;

        var bounds = new InlineBoxBounds();
        bounds.Include(span, 30f, 12f, 30f + width, 12f + 20f);
        bounds.Apply(container);

        Assert.That(span.X, Is.EqualTo(30f).Within(Tol));
        Assert.That(span.Y, Is.EqualTo(12f).Within(Tol));
        Assert.That(span.Width, Is.EqualTo(width).Within(Tol));
        Assert.That(span.Height, Is.EqualTo(20f).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(2f).Within(Tol));
        Assert.That(span.Fragments[0].Top, Is.EqualTo(2f).Within(Tol));
        Assert.That(span.Fragments[0].BaselineY, Is.EqualTo(14f).Within(Tol));
        Assert.That(span.Children[0].X, Is.EqualTo(0f).Within(Tol));
        Assert.That(span.Children[0].Width, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Three levels relative and absolute unchanged.</summary>
    [Test]
    public void ThreeLevelsRelativeAndAbsoluteUnchanged()
    {
        LayoutBox inner = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("x"));
        LayoutBox middle = TestBoxes.Box(Display.Inline, null, inner);
        LayoutBox outer = TestBoxes.Box(Display.Inline, null, middle);
        LayoutBox container = TestBoxes.Box(Display.Block, null, outer);
        const float outerLeft = 10f, outerTop = 3f;
        const float middleLeft = 25f, middleTop = 9f;
        const float innerLeft = 41f, innerTop = 17f;

        var bounds = new InlineBoxBounds();
        bounds.Include(outer, outerLeft, outerTop, 70f, 43f);
        bounds.Include(middle, middleLeft, middleTop, 65f, 39f);
        bounds.Include(inner, innerLeft, innerTop, 60f, 37f);
        bounds.Apply(container);

        Assert.That(outer.X, Is.EqualTo(outerLeft).Within(Tol));
        Assert.That(outer.Y, Is.EqualTo(outerTop).Within(Tol));
        Assert.That(middle.X, Is.EqualTo(middleLeft - outerLeft).Within(Tol));
        Assert.That(middle.Y, Is.EqualTo(middleTop - outerTop).Within(Tol));
        Assert.That(inner.X, Is.EqualTo(innerLeft - middleLeft).Within(Tol));
        Assert.That(inner.Y, Is.EqualTo(innerTop - middleTop).Within(Tol));
        Assert.That(AbsoluteX(inner), Is.EqualTo(innerLeft).Within(Tol));
        Assert.That(AbsoluteY(inner), Is.EqualTo(innerTop).Within(Tol));
        Assert.That(AbsoluteX(middle), Is.EqualTo(middleLeft).Within(Tol));
        Assert.That(AbsoluteY(middle), Is.EqualTo(middleTop).Within(Tol));
    }

    /// <summary>Image inside nested span.</summary>
    [Test]
    public void ImageInsideNestedSpan()
    {
        float width = TextWidth("AB");
        LayoutBox inner = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("AB"));
        LayoutBox image = TestBoxes.Box(Display.InlineBlock, null);
        image.X = 55f; image.Y = 24f; image.Width = 18f; image.Height = 9f;
        image.Replaced = new ReplacedSize(18f, 9f, true);
        Fragment(image, 56f, 25f, 30f);
        LayoutBox outer = TestBoxes.Box(Display.Inline, null, inner, image);
        LayoutBox container = TestBoxes.Box(Display.Block, null, outer);
        float innerLeft = 12f, innerTop = 6f;
        float outerTop = 4f;
        float outerRight = 12f + width + 2f + 18f;
        float outerBottom = 4f + 22f;

        var bounds = new InlineBoxBounds();
        bounds.Include(inner, innerLeft, innerTop, innerLeft + width, innerTop + 15f);
        bounds.Include(outer, 10f, outerTop, outerRight, outerBottom);
        bounds.Apply(container);

        Assert.That(inner.X, Is.EqualTo(innerLeft - 10f).Within(Tol));
        Assert.That(inner.Y, Is.EqualTo(innerTop - outerTop).Within(Tol));
        Assert.That(image.X, Is.EqualTo(55f - 10f).Within(Tol));
        Assert.That(image.Y, Is.EqualTo(24f - outerTop).Within(Tol));
        Assert.That(image.Width, Is.EqualTo(18f).Within(Tol));
        Assert.That(image.Fragments[0].X, Is.EqualTo(56f).Within(Tol));
    }

    /// <summary>Union over three lines middle widest.</summary>
    [Test]
    public void UnionOverThreeLinesMiddleWidest()
    {
        LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("a"));
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);
        float width = TextWidth("a");

        var bounds = new InlineBoxBounds();
        bounds.Include(span, 20f, 0f, 20f + width, 10f);
        bounds.Include(span, 5f, 10f, 95f, 25f);
        bounds.Include(span, 30f, 25f, 30f + width, 35f);
        bounds.Apply(container);

        Assert.That(span.X, Is.EqualTo(5f).Within(Tol));
        Assert.That(span.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(span.Width, Is.EqualTo(90f).Within(Tol));
        Assert.That(span.Height, Is.EqualTo(35f).Within(Tol));
    }

    /// <summary>Span without rectangle with out of flow child inside span with one.</summary>
    [Test]
    public void SpanWithoutRectangleWithOutOfFlowChildInsideSpanWithOne()
    {
        LayoutBox outOfFlow = TestBoxes.Box(Display.Block, s => s.Position = Position.Absolute);
        outOfFlow.StaticX = 48f; outOfFlow.StaticY = 29f;
        LayoutBox inner = TestBoxes.Box(Display.Inline, null, outOfFlow);
        LayoutBox outer = TestBoxes.Box(Display.Inline, null, inner);
        LayoutBox container = TestBoxes.Box(Display.Block, null, outer);
        inner.X = 7f; inner.Y = 8f; inner.Width = 9f; inner.Height = 9f;

        var bounds = new InlineBoxBounds();
        bounds.Include(outer, 20f, 11f, 80f, 41f);
        bounds.Apply(container);

        Assert.That(inner.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(inner.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(outOfFlow.StaticX, Is.EqualTo(48f - 20f).Within(Tol));
        Assert.That(outOfFlow.StaticY, Is.EqualTo(29f - 11f).Within(Tol));
    }

    /// <summary>Text boxes and br are zero.</summary>
    [Test]
    public void TextBoxesAndBrAreZero()
    {
        LayoutBox text = TestBoxes.Text("hi");
        text.X = 3f; text.Y = 4f; text.Width = 5f; text.Height = 6f;
        LayoutBox br = TestBoxes.Box(Display.Inline);
        br.Element = new Document().CreateElement("br");
        br.X = 11f; br.Y = 12f; br.Width = 13f; br.Height = 14f;
        LayoutBox span = TestBoxes.Box(Display.Inline, null, text, br, TestBoxes.Text("z"));
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);

        var bounds = new InlineBoxBounds();
        bounds.Include(span, 4f, 5f, 20f, 9f);
        bounds.Apply(container);

        Assert.That(text.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(text.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(text.Width, Is.EqualTo(0f).Within(Tol));
        Assert.That(text.Height, Is.EqualTo(0f).Within(Tol));
        Assert.That(br.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(br.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(br.Width, Is.EqualTo(0f).Within(Tol));
        Assert.That(br.Height, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Content of atomic box is not moved.</summary>
    [Test]
    public void ContentOfAtomicBoxIsNotMoved()
    {
        LayoutBox innerSpan = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("in"));
        innerSpan.X = 31f; innerSpan.Y = 21f; innerSpan.Width = 12f; innerSpan.Height = 8f;
        LayoutBox atomic = TestBoxes.Box(Display.InlineBlock, null, innerSpan);
        atomic.X = 53f; atomic.Y = 35f; atomic.Width = 30f; atomic.Height = 20f;
        Fragment(atomic, 54f, 36f, 48f);
        LayoutBox span = TestBoxes.Box(Display.Inline, null, atomic);
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);

        var bounds = new InlineBoxBounds();
        bounds.Include(span, 40f, 20f, 90f, 60f);
        bounds.Include(innerSpan, 31f, 21f, 43f, 29f);
        bounds.Apply(container);

        Assert.That(atomic.X, Is.EqualTo(53f - 40f).Within(Tol));
        Assert.That(atomic.Y, Is.EqualTo(35f - 20f).Within(Tol));
        Assert.That(innerSpan.X, Is.EqualTo(31f).Within(Tol));
        Assert.That(innerSpan.Y, Is.EqualTo(21f).Within(Tol));
        Assert.That(atomic.Fragments[0].X, Is.EqualTo(54f).Within(Tol));
    }

    /// <summary>Negative coordinates.</summary>
    [Test]
    public void NegativeCoordinates()
    {
        LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("n"));
        Fragment(span, -3f, -6f, -1f);
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);

        var bounds = new InlineBoxBounds();
        bounds.Include(span, -15f, -8f, 5f, 7f);
        bounds.Apply(container);

        Assert.That(span.X, Is.EqualTo(-15f).Within(Tol));
        Assert.That(span.Y, Is.EqualTo(-8f).Within(Tol));
        Assert.That(span.Width, Is.EqualTo(20f).Within(Tol));
        Assert.That(span.Height, Is.EqualTo(15f).Within(Tol));
        Assert.That(span.Fragments[0].X, Is.EqualTo(12f).Within(Tol));
        Assert.That(span.Fragments[0].Top, Is.EqualTo(2f).Within(Tol));
        Assert.That(span.Fragments[0].BaselineY, Is.EqualTo(7f).Within(Tol));
    }

    /// <summary>Apply after second layout with fresh rectangles gives same result.</summary>
    [Test]
    public void ApplyAfterSecondLayoutWithFreshRectanglesGivesSameResult()
    {
        LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("s"));
        Fragment(span, 41f, 22f, 32f);
        LayoutBox container = TestBoxes.Box(Display.Block, null, span);

        var first = new InlineBoxBounds();
        first.Include(span, 40f, 20f, 70f, 45f);
        first.Apply(container);

        Fragment(span, 41f, 22f, 32f);
        span.FragmentList.RemoveAt(span.Fragments.Count - 1);
        span.FragmentList.Add(new TextFragment { Shaped = new ShapedText(), Style = new ComputedStyle(), X = 42f, Top = 23f, BaselineY = 33f });
        span.X = 999f; span.Y = 999f; span.Width = 999f; span.Height = 999f;

        var second = new InlineBoxBounds();
        second.Include(span, 40f, 20f, 70f, 45f);
        second.Apply(container);

        Assert.That(span.X, Is.EqualTo(40f).Within(Tol));
        Assert.That(span.Y, Is.EqualTo(20f).Within(Tol));
        Assert.That(span.Width, Is.EqualTo(30f).Within(Tol));
        Assert.That(span.Height, Is.EqualTo(25f).Within(Tol));
        Assert.That(span.Fragments[span.Fragments.Count - 1].X, Is.EqualTo(2f).Within(Tol));
    }

    /// <summary>Seeded fuzz: never Throws And Values Stay Finite - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrowsAndValuesStayFinite()
    {
        var random = new SeededRandom(12345);
        for (int i = 0; i < 200; i++)
        {
            LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("f"));
            LayoutBox container = TestBoxes.Box(Display.Block, null, span);
            var bounds = new InlineBoxBounds();
            float Pick()
            {
                float v = (float)(random.NextDouble() * 2000.0 - 1000.0);
                return random.Next(6) switch
                {
                    0 => float.NaN,
                    1 => float.PositiveInfinity,
                    2 => float.NegativeInfinity,
                    3 => 1e9f,
                    4 => -1e9f,
                    _ => v,
                };
            }
            bounds.Include(span, Pick(), Pick(), Pick(), Pick());
            bounds.Include(span, Pick(), Pick(), Pick(), Pick());
            Assert.DoesNotThrow(() => bounds.Apply(container));
            Assert.That(float.IsFinite(span.X), Is.True);
            Assert.That(float.IsFinite(span.Y), Is.True);
            Assert.That(float.IsFinite(span.Width), Is.True);
            Assert.That(float.IsFinite(span.Height), Is.True);
        }
    }

    /// <summary>Load thousands of spans completes.</summary>
    [Test]
    public void LoadThousandsOfSpansCompletes()
    {
        LayoutBox container = TestBoxes.Box(Display.Block);
        var spans = new LayoutBox[3000];
        for (int i = 0; i < spans.Length; i++)
        {
            LayoutBox span = TestBoxes.Box(Display.Inline, null, TestBoxes.Text("x"));
            spans[i] = span;
            span.Parent = container;
            container.ChildList.Add(span);
        }
        var bounds = new InlineBoxBounds();
        for (int i = 0; i < spans.Length; i++)
        {
            float left = i * 2f;
            bounds.Include(spans[i], left, 3f, left + 5f, 13f);
        }
        Assert.DoesNotThrow(() => bounds.Apply(container));
        Assert.That(spans[2999].X, Is.EqualTo(5998f).Within(Tol));
    }
}
