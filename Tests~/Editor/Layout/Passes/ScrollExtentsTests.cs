using HtmlUi.Text;
using System;
using System.Diagnostics;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Passes;

/// <summary>Hand-built box trees checked against the CSS scroll size and scroll position rules.</summary>
[TestFixture]
internal class ScrollExtentsTests
{
    private const float Tol = 0.01f;

    /// <summary>Child.</summary>
    private static LayoutBox Child(float x, float y, float w, float h, Action<ComputedStyle> style = null)
    {
        LayoutBox kid = TestBoxes.Box(Display.Block, style);
        kid.X = x; kid.Y = y; kid.Width = w; kid.Height = h;
        return kid;
    }

    /// <summary>Apply.</summary>
    private static void Apply(LayoutBox root) => ScrollExtents.Apply(root);

    /// <summary>Content smaller than box.</summary>
    [Test]
    public void ContentSmallerThanBox()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowY = Overflow.Auto,
            Child(10f, 20f, 30f, 40f));
        root.Width = 200f; root.Height = 150f;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(200f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(150f).Within(Tol));
    }

    /// <summary>Content larger than box.</summary>
    [Test]
    public void ContentLargerThanBox()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto,
            Child(100f, 50f, 120f, 90f));
        root.Width = 200f; root.Height = 100f;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(220f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(140f).Within(Tol));
    }

    /// <summary>Content with padding bottom.</summary>
    [Test]
    public void ContentWithPaddingBottom()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.OverflowY = Overflow.Hidden;
        }, Child(0f, 150f, 50f, 100f));
        root.Width = 200f; root.Height = 200f;
        root.Padding = new Edges<float>(0f, 0f, 10f, 0f);

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(200f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(260f).Within(Tol));
    }

    /// <summary>Content with borders.</summary>
    [Test]
    public void ContentWithBorders()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.OverflowX = Overflow.Hidden;
            s.BorderWidth = new Edges<float>(3f, 15f, 7f, 5f);
        }, Child(205f, 195f, 100f, 80f));
        root.Width = 200f; root.Height = 150f;
        root.Border = new Edges<float>(3f, 15f, 7f, 5f);

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(300f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(272f).Within(Tol));
    }

    /// <summary>Nested visible overflow reaches through two parents.</summary>
    [Test]
    public void NestedVisibleOverflowReachesThroughTwoParents()
    {
        LayoutBox leaf = Child(5f, 15f, 210f, 90f);
        LayoutBox mid = TestBoxes.Box(Display.Block, null, leaf);
        mid.X = 30f; mid.Y = 20f; mid.Width = 100f; mid.Height = 100f;
        LayoutBox root = TestBoxes.Box(Display.Block, null, mid);
        root.Width = 200f; root.Height = 150f;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(245f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(150f).Within(Tol));
        Assert.That(mid.ScrollHeight, Is.EqualTo(105f).Within(Tol));
    }

    /// <summary>Clipping child does not pass on its content.</summary>
    [Test]
    public void ClippingChildDoesNotPassOnItsContent()
    {
        LayoutBox leaf = Child(0f, 60f, 300f, 400f);
        LayoutBox mid = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Hidden, leaf);
        mid.X = 10f; mid.Y = 10f; mid.Width = 100f; mid.Height = 100f;
        LayoutBox root = TestBoxes.Box(Display.Block, null, mid);
        root.Width = 200f; root.Height = 150f;

        Apply(root);

        Assert.That(mid.ScrollWidth, Is.EqualTo(300f).Within(Tol));
        Assert.That(root.ScrollWidth, Is.EqualTo(200f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(150f).Within(Tol));
    }

    /// <summary>Absolute child in non positioned scroller counts for ancestor only.</summary>
    [Test]
    public void AbsoluteChildInNonPositionedScrollerCountsForAncestorOnly()
    {
        LayoutBox abs = Child(150f, 120f, 100f, 80f, s => s.Position = Position.Absolute);
        LayoutBox scroller = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto, abs);
        scroller.X = 10f; scroller.Y = 10f; scroller.Width = 120f; scroller.Height = 120f;
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.Position = Position.Relative, scroller);
        root.Width = 300f; root.Height = 300f;

        Apply(root);

        Assert.That(scroller.ScrollWidth, Is.EqualTo(120f).Within(Tol));
        Assert.That(scroller.ScrollHeight, Is.EqualTo(120f).Within(Tol));
        Assert.That(root.ScrollWidth, Is.EqualTo(300f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(300f).Within(Tol));
    }

    /// <summary>Absolute child of positioned scroller counts.</summary>
    [Test]
    public void AbsoluteChildOfPositionedScrollerCounts()
    {
        LayoutBox abs = Child(150f, 120f, 100f, 80f, s => s.Position = Position.Absolute);
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Auto;
        }, abs);
        root.Width = 200f; root.Height = 100f;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(250f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(200f).Within(Tol));
    }

    /// <summary>Fixed never counts.</summary>
    [Test]
    public void FixedNeverCounts()
    {
        LayoutBox fixedKid = Child(500f, 500f, 400f, 300f, s => s.Position = Position.Fixed);
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Auto;
        }, fixedKid, Child(10f, 20f, 30f, 40f));
        root.Width = 200f; root.Height = 150f;
        fixedKid.ChildList.Add(Child(0f, 0f, 900f, 900f));
        fixedKid.Children[0].Parent = fixedKid;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(200f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(150f).Within(Tol));
        Assert.That(fixedKid.ScrollWidth, Is.EqualTo(900f).Within(Tol));
    }

    /// <summary>Negative positions do not shrink.</summary>
    [Test]
    public void NegativePositionsDoNotShrink()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto,
            Child(-80f, -60f, 100f, 90f));
        root.Width = 200f; root.Height = 150f;

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(200f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(150f).Within(Tol));
    }

    /// <summary>Text fragments reach.</summary>
    [Test]
    public void TextFragmentsReach()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto);
        root.Width = 200f; root.Height = 100f;
        root.FragmentList.Add(new TextFragment { Shaped = new ShapedText(), Style = new ComputedStyle(), X = 180f, Width = 80f, Top = 70f, Height = 50f });
        root.FragmentList.Add(new TextFragment { Shaped = new ShapedText(), Style = new ComputedStyle(), X = 10f, Width = 20f, Top = 5f, Height = 10f });

        Apply(root);

        Assert.That(root.ScrollWidth, Is.EqualTo(260f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(120f).Within(Tol));
    }

    /// <summary>Scroll position kept from previous layout.</summary>
    [Test]
    public void ScrollPositionKeptFromPreviousLayout()
    {
        LayoutBox previous = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto);
        previous.ScrollX = 12f; previous.ScrollY = 34f;
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.OverflowX = Overflow.Auto;
            s.OverflowY = Overflow.Auto;
        }, Child(0f, 0f, 300f, 250f));
        root.Width = 200f; root.Height = 100f;
        root.Element.SetBox(previous);

        Apply(root);

        Assert.That(root.ScrollX, Is.EqualTo(12f).Within(Tol));
        Assert.That(root.ScrollY, Is.EqualTo(34f).Within(Tol));
    }

    /// <summary>Scroll position clamped when content got shorter.</summary>
    [Test]
    public void ScrollPositionClampedWhenContentGotShorter()
    {
        LayoutBox previous = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto);
        previous.ScrollX = 500f; previous.ScrollY = 400f;
        LayoutBox root = TestBoxes.Box(Display.Block, s =>
        {
            s.OverflowX = Overflow.Auto;
            s.OverflowY = Overflow.Auto;
        }, Child(0f, 0f, 300f, 250f));
        root.Width = 200f; root.Height = 100f;
        root.Element.SetBox(previous);

        Apply(root);

        Assert.That(root.ScrollX, Is.EqualTo(100f).Within(Tol));
        Assert.That(root.ScrollY, Is.EqualTo(150f).Within(Tol));
    }

    /// <summary>Scroll position zero for visible overflow.</summary>
    [Test]
    public void ScrollPositionZeroForVisibleOverflow()
    {
        LayoutBox previous = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto);
        previous.ScrollX = 50f; previous.ScrollY = 60f;
        LayoutBox root = TestBoxes.Box(Display.Block, null, Child(0f, 0f, 300f, 250f));
        root.Width = 200f; root.Height = 100f;
        root.Element.SetBox(previous);

        Apply(root);

        Assert.That(root.ScrollX, Is.EqualTo(0f).Within(Tol));
        Assert.That(root.ScrollY, Is.EqualTo(0f).Within(Tol));
        Assert.That(root.ScrollWidth, Is.EqualTo(300f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(250f).Within(Tol));
    }

    /// <summary>Na n sizes stay finite.</summary>
    [Test]
    public void NaNSizesStayFinite()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto,
            Child(float.NaN, 20f, float.NaN, 40f));
        root.Width = float.NaN; root.Height = 100f;

        Assert.DoesNotThrow(() => Apply(root));
        Assert.That(float.IsFinite(root.ScrollWidth), Is.True);
        Assert.That(float.IsFinite(root.ScrollHeight), Is.True);
        Assert.That(root.ScrollWidth, Is.EqualTo(0f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(100f).Within(Tol));
    }

    /// <summary>Deep and wide completes fast.</summary>
    [Test]
    public void DeepAndWideCompletesFast()
    {
        LayoutBox deep = TestBoxes.Box(Display.Block);
        deep.Width = 10f; deep.Height = 10f;
        LayoutBox current = deep;
        for (int i = 0; i < 300; i++)
        {
            LayoutBox next = TestBoxes.Box(Display.Block, null, current);
            next.Width = 10f; next.Height = 10f;
            next.X = 1f; next.Y = 1f;
            current = next;
        }
        LayoutBox wide = TestBoxes.Box(Display.Block);
        wide.Width = 800f; wide.Height = 600f;
        for (int i = 0; i < 10000; i++)
        {
            LayoutBox kid = TestBoxes.Box(Display.Block);
            kid.Parent = wide;
            kid.X = i; kid.Y = 0f; kid.Width = 5f; kid.Height = 5f;
            wide.ChildList.Add(kid);
        }
        LayoutBox root = TestBoxes.Box(Display.Block, null, current, wide);
        root.Width = 800f; root.Height = 600f;

        var watch = Stopwatch.StartNew();
        Assert.DoesNotThrow(() => Apply(root));
        watch.Stop();

        Assert.That(watch.ElapsedMilliseconds, Is.LessThan(100));
        Assert.That(float.IsFinite(root.ScrollWidth), Is.True);
        Assert.That(wide.ScrollWidth, Is.EqualTo(10004f).Within(Tol));
    }

    /// <summary>Seeded fuzz: never Throws And Stays Finite - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrowsAndStaysFinite()
    {
        var random = new SeededRandom(12345);
        for (int i = 0; i < 200; i++)
        {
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
            var overflows = new[] { Overflow.Visible, Overflow.Hidden, Overflow.Auto, Overflow.Scroll };
            LayoutBox kid = TestBoxes.Box(Display.Block, s =>
            {
                s.Position = random.Next(4) switch { 0 => Position.Absolute, 1 => Position.Fixed, _ => Position.Static };
            });
            kid.X = Pick(); kid.Y = Pick(); kid.Width = Pick(); kid.Height = Pick();
            LayoutBox root = TestBoxes.Box(Display.Block, s =>
            {
                s.OverflowX = overflows[random.Next(overflows.Length)];
                s.OverflowY = overflows[random.Next(overflows.Length)];
                if (random.Next(2) == 0) s.Position = Position.Relative;
            }, kid);
            root.Width = Pick(); root.Height = Pick();
            root.Border = new Edges<float>(Pick(), Pick(), Pick(), Pick());
            root.Padding = new Edges<float>(Pick(), Pick(), Pick(), Pick());
            Assert.DoesNotThrow(() => Apply(root));
            Assert.That(float.IsFinite(root.ScrollWidth), Is.True);
            Assert.That(float.IsFinite(root.ScrollHeight), Is.True);
            Assert.That(float.IsFinite(root.ScrollX), Is.True);
            Assert.That(float.IsFinite(root.ScrollY), Is.True);
        }
    }

    /// <summary>Load thousands of children completes.</summary>
    [Test]
    public void LoadThousandsOfChildrenCompletes()
    {
        LayoutBox root = TestBoxes.Box(Display.Block, s => s.OverflowX = Overflow.Auto);
        root.Width = 800f; root.Height = 600f;
        for (int i = 0; i < 5000; i++)
        {
            LayoutBox kid = TestBoxes.Box(Display.Block);
            kid.Parent = root;
            kid.X = i * 3f; kid.Y = i * 2f; kid.Width = 10f; kid.Height = 10f;
            root.ChildList.Add(kid);
        }
        Assert.DoesNotThrow(() => Apply(root));
        Assert.That(root.ScrollWidth, Is.EqualTo(15007f).Within(Tol));
        Assert.That(root.ScrollHeight, Is.EqualTo(10008f).Within(Tol));
    }
}
