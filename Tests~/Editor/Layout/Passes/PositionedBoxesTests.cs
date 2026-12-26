using System;
using System.Diagnostics;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Passes;

/// <summary>Absolute and fixed placement against hand-computed blocks, through the fake leaf layout.</summary>
[TestFixture]
public class PositionedBoxesTests
{
    private const float Tol = 0.01f;

    /// <summary>E.</summary>
    private static Edges<float> E(float top, float right, float bottom, float left) => new(top, right, bottom, left);

    /// <summary>B.</summary>
    private static float B(float value) => BoxSizer.Finite(value);

    /// <summary>Ctx.</summary>
    private static LayoutContext Ctx() => TestBoxes.Context();

    /// <summary>Root at.</summary>
    private static LayoutBox RootAt(float x, float y, float w, float h, Action<ComputedStyle> style, params LayoutBox[] children)
    {
        var box = TestBoxes.Box(Display.Block, style, children);
        box.X = x;
        box.Y = y;
        box.Width = w;
        box.Height = h;
        return box;
    }

    /// <summary>Make.</summary>
    private static LayoutBox Make(string tag, Action<ComputedStyle> style, params LayoutBox[] children)
    {
        var computed = new ComputedStyle { Display = Display.Block };
        style?.Invoke(computed);
        var box = new LayoutBox { Kind = BoxKind.Element, Style = computed, Display = Display.Block };
        foreach (LayoutBox child in children)
        {
            child.Parent = box;
            box.ChildList.Add(child);
        }
        bool inline = false;
        foreach (LayoutBox child in children) inline |= child.IsInlineLevel && !child.IsOutOfFlow;
        box.HasInlineContent = inline;
        return box;
    }

    /// <summary>Child of.</summary>
    private static LayoutBox ChildOf(LayoutBox parent, Action<ComputedStyle> style, float x, float y, float w, float h)
    {
        var box = TestBoxes.Box(Display.Block, style);
        box.X = x; box.Y = y; box.Width = w; box.Height = h;
        box.Parent = parent;
        parent.ChildList.Add(box);
        return box;
    }

    /// <summary>Assert pos.</summary>
    private static void AssertPos(LayoutBox box, float x, float y)
    {
        Assert.That(box.X, Is.EqualTo(x).Within(Tol), "X");
        Assert.That(box.Y, Is.EqualTo(y).Within(Tol), "Y");
    }

    /// <summary>Assert size.</summary>
    private static void AssertSize(LayoutBox box, float w, float h)
    {
        Assert.That(box.Width, Is.EqualTo(w).Within(Tol), "Width");
        Assert.That(box.Height, Is.EqualTo(h).Within(Tol), "Height");
    }

    /// <summary>Left top position from containing block.</summary>
    [Test]
    public void LeftTop_PositionFromContainingBlock()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(20f), Length.Auto, Length.Auto, Length.FromPx(10f)); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        AssertPos(child, 10f, 20f);
        AssertSize(child, 50f, 30f);
    }

    /// <summary>Right bottom position from end edges.</summary>
    [Test]
    public void RightBottom_PositionFromEndEdges()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.Auto, Length.FromPx(15f), Length.FromPx(25f), Length.Auto); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        AssertPos(child, 800f - 15f - 50f, 600f - 25f - 30f);
    }

    /// <summary>All insets zero auto size stretches to padding box.</summary>
    [Test]
    public void AllInsetsZero_AutoSizeStretchesToPaddingBox()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.Auto; s.Height = Length.Auto; s.Inset = new Edges<Length>(Length.Zero, Length.Zero, Length.Zero, Length.Zero); });
        var root = RootAt(100f, 50f, 400f, 300f, s => s.Position = Position.Relative, child);
        root.Border = E(10f, 20f, 30f, 40f); root.Padding = E(5f, 6f, 7f, 8f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        AssertSize(child, 400f - 40f - 20f, 300f - 10f - 30f);
        AssertPos(child, 40f, 10f);
    }

    /// <summary>Insets10 max width clamps stretched size.</summary>
    [Test]
    public void Insets10MaxWidth_ClampsStretchedSize()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.Auto; s.MaxWidth = Length.FromPx(120f); s.Inset = new Edges<Length>(Length.Auto, Length.FromPx(10f), Length.Auto, Length.FromPx(10f)); s.Height = Length.FromPx(40f); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.Width, Is.EqualTo(120f).Within(Tol));
        Assert.That(child.X, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Centred left right zero width100 auto margins.</summary>
    [Test]
    public void Centred_LeftRightZeroWidth100AutoMargins()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(100f); s.Inset = new Edges<Length>(Length.Auto, Length.Zero, Length.Auto, Length.Zero); s.Margin = new Edges<Length>(Length.Zero, Length.Auto, Length.Zero, Length.Auto); s.Height = Length.FromPx(40f); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.X, Is.EqualTo(350f).Within(Tol));
        Assert.That(child.Margin.Left, Is.EqualTo(350f).Within(Tol));
        Assert.That(child.Margin.Right, Is.EqualTo(350f).Within(Tol));
    }

    /// <summary>One auto margin takes free space.</summary>
    [Test]
    public void OneAutoMargin_TakesFreeSpace()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(100f); s.Inset = new Edges<Length>(Length.Auto, Length.FromPx(20f), Length.Auto, Length.FromPx(20f)); s.Margin = new Edges<Length>(Length.Zero, Length.FromPx(10f), Length.Zero, Length.Auto); s.Height = Length.FromPx(40f); s.Inset = new Edges<Length>(Length.Auto, Length.FromPx(20f), Length.Auto, Length.FromPx(20f)); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        float free = 800f - 20f - 20f - 10f - 0f - 100f;
        Assert.That(child.Margin.Left, Is.EqualTo(free).Within(Tol));
        Assert.That(child.X, Is.EqualTo(20f + free).Within(Tol));
    }

    /// <summary>Percent insets resolve against block size.</summary>
    [Test]
    public void PercentInsets_ResolveAgainstBlockSize()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPercent(10f), Length.Auto, Length.Auto, Length.FromPercent(25f)); });
        var root = RootAt(40f, 60f, 400f, 200f, s => s.Position = Position.Relative, child);
        root.Border = E(4f, 4f, 4f, 4f); root.Padding = E(10f, 10f, 10f, 10f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        float blockW = 400f - 8f;
        float blockH = 200f - 8f;
        Assert.That(child.X, Is.EqualTo(40f + 4f + blockW * 0.25f - 40f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(60f + 4f + blockH * 0.10f - 60f).Within(Tol));
    }

    /// <summary>Static position align zero half and one.</summary>
    [Test]
    public void StaticPosition_AlignZeroHalfAndOne()
    {
        for (int i = 0; i < 3; i++)
        {
            float align = i == 0 ? 0f : i == 1 ? 0.5f : 1f;
            var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(80f); s.Height = Length.FromPx(30f); });
            var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
            child.StaticX = 200f; child.StaticY = 100f; child.StaticAlignX = align; child.StaticAlignY = align;
            root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
            new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
            Assert.That(child.X, Is.EqualTo(200f - (80f) * align).Within(Tol), $"align {align} X");
            Assert.That(child.Y, Is.EqualTo(100f - (30f) * align).Within(Tol), $"align {align} Y");
        }
    }

    /// <summary>Containing block nearest positioned ancestor two levels up.</summary>
    [Test]
    public void ContainingBlock_NearestPositionedAncestorTwoLevelsUp()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(5f), Length.Auto, Length.Auto, Length.FromPx(7f)); });
        var mid = Make("div", s => { s.Position = Position.Static; }, child);
        mid.X = 30f; mid.Y = 40f; mid.Width = 200f; mid.Height = 200f;
        var root = RootAt(100f, 50f, 800f, 600f, s => s.Position = Position.Relative, mid);
        root.Border = E(10f, 10f, 10f, 10f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        mid.Border = E(0f, 0f, 0f, 0f); mid.Padding = E(0f, 0f, 0f, 0f); mid.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.X, Is.EqualTo(10f + 7f - 30f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(10f + 5f - 40f).Within(Tol));
    }

    /// <summary>Absolute inside absolute uses inner padding box.</summary>
    [Test]
    public void AbsoluteInsideAbsolute_UsesInnerPaddingBox()
    {
        var inner = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(20f); s.Height = Length.FromPx(20f); s.Inset = new Edges<Length>(Length.Zero, Length.Auto, Length.Auto, Length.Zero); });
        var outer = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(200f); s.Height = Length.FromPx(200f); s.Inset = new Edges<Length>(Length.FromPx(50f), Length.Auto, Length.Auto, Length.FromPx(60f)); }, inner);
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, outer);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        outer.Border = E(5f, 5f, 5f, 5f); outer.Padding = E(15f, 15f, 15f, 15f); outer.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        AssertPos(outer, 60f, 50f);
        Assert.That(inner.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(inner.Y, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Fixed inside positioned uses viewport.</summary>
    [Test]
    public void FixedInsidePositioned_UsesViewport()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Fixed; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(10f), Length.Auto, Length.Auto, Length.FromPx(20f)); });
        var mid = Make("div", s => s.Position = Position.Relative, child);
        mid.X = 100f; mid.Y = 80f; mid.Width = 300f; mid.Height = 300f;
        mid.Border = E(0f, 0f, 0f, 0f); mid.Padding = E(0f, 0f, 0f, 0f); mid.Margin = E(0f, 0f, 0f, 0f);
        var root = RootAt(0f, 0f, 800f, 600f, s => { }, mid);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.X, Is.EqualTo(20f - 100f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(10f - 80f).Within(Tol));
    }

    /// <summary>Fixed inside transformed uses transformed box.</summary>
    [Test]
    public void FixedInsideTransformed_UsesTransformedBox()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Fixed; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(10f), Length.Auto, Length.Auto, Length.FromPx(20f)); });
        var mid = Make("div", s => { s.Position = Position.Static; s.Transform = [new TranslateFunction(Length.FromPx(5f), Length.Zero)]; }, child);
        mid.X = 100f; mid.Y = 80f; mid.Width = 300f; mid.Height = 300f;
        mid.Border = E(6f, 6f, 6f, 6f); mid.Padding = E(0f, 0f, 0f, 0f); mid.Margin = E(0f, 0f, 0f, 0f);
        var root = RootAt(0f, 0f, 800f, 600f, s => { }, mid);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.X, Is.EqualTo(100f + 6f + 20f - 100f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(80f + 6f + 10f - 80f).Within(Tol));
    }

    /// <summary>No positioned ancestor uses viewport.</summary>
    [Test]
    public void NoPositionedAncestor_UsesViewport()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(15f), Length.Auto, Length.Auto, Length.FromPx(25f)); });
        var mid = Make("div", s => s.Position = Position.Static, child);
        mid.X = 50f; mid.Y = 60f; mid.Width = 200f; mid.Height = 200f;
        mid.Border = E(0f, 0f, 0f, 0f); mid.Padding = E(0f, 0f, 0f, 0f); mid.Margin = E(0f, 0f, 0f, 0f);
        var root = RootAt(0f, 0f, 800f, 600f, s => { }, mid);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        Assert.That(child.X, Is.EqualTo(25f - 50f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(15f - 60f).Within(Tol));
    }

    /// <summary>Replaced with all insets keeps its size.</summary>
    [Test]
    public void ReplacedWithAllInsets_KeepsItsSize()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(64f); s.Height = Length.FromPx(48f); s.Inset = new Edges<Length>(Length.Zero, Length.Zero, Length.Zero, Length.Zero); });
        child.Replaced = new ReplacedSize(64f, 48f, true);
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        var fake = new FakeBoxLayout(Ctx());
        new PositionedBoxes(fake).Apply(root);
        AssertSize(child, 64f, 48f);
        AssertPos(child, 0f, 0f);
        Assert.That(fake.Layouts, Is.GreaterThan(0));
    }

    /// <summary>Negative insets place outside.</summary>
    [Test]
    public void NegativeInsets_PlaceOutside()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(-20f), Length.Auto, Length.Auto, Length.FromPx(-10f)); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root);
        AssertPos(child, -10f, -20f);
    }

    /// <summary>Na n insets stay finite.</summary>
    [Test]
    public void NaNInsets_StayFinite()
    {
        var child = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(50f); s.Height = Length.FromPx(30f); s.Inset = new Edges<Length>(Length.FromPx(float.NaN), Length.Auto, Length.Auto, Length.FromPx(float.NaN)); });
        var root = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative, child);
        root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
        Assert.DoesNotThrow(() => new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root));
        Assert.That(float.IsFinite(child.X), Is.True);
        Assert.That(float.IsFinite(child.Y), Is.True);
    }

    /// <summary>Seeded fuzz: insets Stay Finite And Complete - never throws and stays bounded.</summary>
    [Test]
    public void Fuzz_SeededInsetsStayFiniteAndComplete()
    {
        var rng = new Random(12345);
        for (int i = 0; i < 200; i++)
        {
            float left = (float)(rng.NextDouble() * 2000.0 - 1000.0);
            float top = (float)(rng.NextDouble() * 2000.0 - 1000.0);
            float w = (float)(rng.NextDouble() * 500.0);
            float h = (float)(rng.NextDouble() * 500.0);
            var child = TestBoxes.Box(Display.Block, s =>
            {
                s.Position = Position.Absolute;
                s.Width = Length.FromPx(w);
                s.Height = Length.FromPx(h);
                s.Inset = new Edges<Length>(Length.FromPx(top), Length.Auto, Length.Auto, Length.FromPx(left));
            });
            var root = RootAt(0f, 0f, 800f, 600f, s2 => s2.Position = Position.Relative, child);
            root.Border = E(0f, 0f, 0f, 0f); root.Padding = E(0f, 0f, 0f, 0f); root.Margin = E(0f, 0f, 0f, 0f);
            Assert.DoesNotThrow(() => new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(root));
            Assert.That(float.IsFinite(child.X), Is.True);
            Assert.That(float.IsFinite(child.Y), Is.True);
            Assert.That(child.Width, Is.EqualTo(B(w)).Within(Tol));
            Assert.That(child.Height, Is.EqualTo(B(h)).Within(Tol));
        }
    }

    /// <summary>Load deep chain and many siblings complete.</summary>
    [Test]
    public void Load_DeepChainAndManySiblingsComplete()
    {
        var deepest = TestBoxes.Box(Display.Block, s => { s.Position = Position.Relative; s.Width = Length.FromPx(10f); s.Height = Length.FromPx(10f); });
        deepest.X = 0f; deepest.Y = 0f;
        LayoutBox current = deepest;
        LayoutBox absBox = null;
        for (int depth = 0; depth < 300; depth++)
        {
            if (depth % 10 == 0)
            {
                LayoutBox abs = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(20f); s.Height = Length.FromPx(20f); s.Inset = new Edges<Length>(Length.Zero, Length.Auto, Length.Auto, Length.Zero); });
                abs.X = 10f; abs.Y = 10f; abs.Width = 20f; abs.Height = 20f;
                var wrapper = Make("div", s => s.Position = Position.Static, abs, current);
                wrapper.X = 1f; wrapper.Y = 1f; wrapper.Width = 500f; wrapper.Height = 500f;
                if (absBox == null) absBox = abs;
                current = wrapper;
            }
            else
            {
                var wrapper = Make("div", s => s.Position = Position.Static, current);
                wrapper.X = 1f; wrapper.Y = 1f; wrapper.Width = 500f; wrapper.Height = 500f;
                current = wrapper;
            }
        }
        var siblingRoot = RootAt(0f, 0f, 800f, 600f, s => s.Position = Position.Relative);
        siblingRoot.Border = E(0f, 0f, 0f, 0f); siblingRoot.Padding = E(0f, 0f, 0f, 0f); siblingRoot.Margin = E(0f, 0f, 0f, 0f);
        for (int i = 0; i < 5000; i++)
        {
            var sib = TestBoxes.Box(Display.Block, s => { s.Position = Position.Absolute; s.Width = Length.FromPx(10f); s.Height = Length.FromPx(10f); s.Inset = new Edges<Length>(Length.FromPx(i % 100), Length.Auto, Length.Auto, Length.FromPx(i % 50)); });
            sib.Parent = siblingRoot;
            siblingRoot.ChildList.Add(sib);
        }
        var sw = Stopwatch.StartNew();
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(current);
        new PositionedBoxes(new FakeBoxLayout(Ctx())).Apply(siblingRoot);
        sw.Stop();
        Assert.That(float.IsFinite(absBox.X), Is.True);
        Assert.That(siblingRoot.Children[4999].X, Is.EqualTo(4999 % 50).Within(Tol));
        Assert.That(sw.ElapsedMilliseconds, Is.LessThan(5000), "load test must complete quickly");
    }
}
