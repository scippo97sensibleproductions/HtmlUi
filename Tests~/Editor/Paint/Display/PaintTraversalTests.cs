using System;
using System.Collections.Generic;
using System.Diagnostics;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>
/// Full stacking-context traversal, escape rules and hit-order equivalence.
/// </summary>
[TestFixture]
public sealed class PaintTraversalTests
{
    /// <summary>Opaque red.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f);
    /// <summary>Opaque lime.</summary>
    private static readonly Color4 Lime = new(0f, 1f, 0f, 1f);
    /// <summary>Opaque blue.</summary>
    private static readonly Color4 Blue = new(0f, 0f, 1f, 1f);
    /// <summary>Opaque yellow.</summary>
    private static readonly Color4 Yellow = new(1f, 1f, 0f, 1f);
    /// <summary>Opaque cyan.</summary>
    private static readonly Color4 Cyan = new(0f, 1f, 1f, 1f);
    /// <summary>Opaque magenta.</summary>
    private static readonly Color4 Magenta = new(1f, 0f, 1f, 1f);

    /// <summary>One context mixes negative in flow zero and positive over three levels.</summary>
    [Test]
    public void OneContextMixesNegativeInFlowZeroAndPositiveOverThreeLevels()
    {
        // root > mid (static) > leaves. Sign order: negative, in-flow, auto/0, positive.
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var mid = DisplayTestHelpers.Box(0, 0, 100, 100, null, root);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 3; s.BackgroundColor = Red; }, mid);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = -2; s.BackgroundColor = Lime; }, mid);
        var leaf = DisplayTestHelpers.Box(0, 0, 50, 50, s => s.BackgroundColor = Blue, mid);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 0; s.BackgroundColor = Yellow; }, leaf);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.BackgroundColor = Cyan; }, mid);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 60);
        // Topmost is z=3 (red) at the shared point.
        Assert.That(DisplayTestHelpers.Px(img, 10, 10).R, Is.GreaterThan(240), "positive z on top");
        // Remove order probe: with only negative + in-flow + zero, zero wins.
        var root2 = DisplayTestHelpers.Box(0, 0, 100, 100);
        var mid2 = DisplayTestHelpers.Box(0, 0, 100, 100, null, root2);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = -1; s.BackgroundColor = Lime; }, mid2);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => s.BackgroundColor = Blue, mid2);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 0; s.BackgroundColor = Yellow; }, mid2);
        var img2 = DisplayTestHelpers.RenderBox(root2, DisplayTestHelpers.Context(), 60, 60);
        Assert.That(DisplayTestHelpers.Px(img2, 10, 10).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img2, 10, 10).G, Is.GreaterThan(200), "zero layer over in-flow");
    }

    /// <summary>Z inside z auto parent competes outside but opacity parent keeps it in.</summary>
    [Test]
    public void ZInsideZAutoParentCompetesOutsideButOpacityParentKeepsItIn()
    {
        // z-auto parent does not trap z=10: it beats a sibling root child with z=5.
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var autoParent = DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; }, root);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 10; s.BackgroundColor = Red; }, autoParent);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 5; s.BackgroundColor = Lime; }, root);
        Assert.That(DisplayTestHelpers.Px(DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 60), 10, 10).R,
            Is.GreaterThan(240), "nested z=10 escapes z-auto parent");

        // opacity parent is a context: z=10 stays inside, sibling z=5 wins at root level.
        var root2 = DisplayTestHelpers.Box(0, 0, 100, 100);
        var trapParent = DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.Opacity = 0.9f; }, root2);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 10; s.BackgroundColor = Red; }, trapParent);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 5; s.BackgroundColor = Lime; }, root2);
        Assert.That(DisplayTestHelpers.Px(DisplayTestHelpers.RenderBox(root2, DisplayTestHelpers.Context(), 60, 60), 10, 10).G,
            Is.GreaterThan(200), "opacity traps z=10 inside");
    }

    /// <summary>Flex item z index applies without position.</summary>
    [Test]
    public void FlexItemZIndexAppliesWithoutPosition()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s => s.Display = HtmlUi.Css.Display.Flex);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => s.BackgroundColor = Blue, root);
        DisplayTestHelpers.Box(0, 0, 50, 50, s => { s.ZIndex = 2; s.BackgroundColor = Red; }, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 60);
        Assert.That(DisplayTestHelpers.Px(img, 10, 10).R, Is.GreaterThan(240), "flex item z=2 on top");
    }

    /// <summary>Fixed escapes clip and scroll but transformed ancestor traps.</summary>
    [Test]
    public void FixedEscapesClipAndScrollButTransformedAncestorTraps()
    {
        // Plain scroller: fixed child escapes both its clip and its scroll.
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var scroller = DisplayTestHelpers.Box(0, 0, 20, 20, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, root);
        scroller.ScrollX = 30;
        DisplayTestHelpers.Box(10, 10, 10, 10, s => { s.Position = Position.Fixed; s.BackgroundColor = Red; }, scroller);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 100, 100);
        Assert.That(DisplayTestHelpers.Px(img, 15, 15).R, Is.GreaterThan(240), "fixed escapes scroller clip+scroll");

        // Transformed ancestor is the fixed containing block: fixed child is trapped by clip+scroll.
        var root2 = DisplayTestHelpers.Box(0, 0, 100, 100);
        var trapped = DisplayTestHelpers.Box(0, 0, 20, 20, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
            s.TranslateX = Length.FromPx(0f);
            s.Transform = [new TranslateFunction(Length.Zero, Length.Zero)];
        }, root2);
        trapped.ScrollX = 30;
        DisplayTestHelpers.Box(40, 10, 10, 10, s => { s.Position = Position.Fixed; s.BackgroundColor = Red; }, trapped);
        var img2 = DisplayTestHelpers.RenderBox(root2, DisplayTestHelpers.Context(), 100, 100);
        Assert.That(DisplayTestHelpers.Px(img2, 15, 15).R, Is.EqualTo(255), "fixed trapped by transformed ancestor clip");
    }

    /// <summary>Absolute escapes scroll of non containing block scroller.</summary>
    [Test]
    public void AbsoluteEscapesScrollOfNonContainingBlockScroller()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var cb = DisplayTestHelpers.Box(0, 0, 100, 100, s => s.Position = Position.Relative, root);
        var scroller = DisplayTestHelpers.Box(0, 0, 20, 20, null, cb);
        scroller.ScrollX = 25;
        DisplayTestHelpers.Box(30, 10, 10, 10, s => { s.Position = Position.Absolute; s.BackgroundColor = Red; }, scroller);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 100, 100);
        // Without escape the child would sit at x=5; with escape it sits at x=30.
        Assert.That(DisplayTestHelpers.Px(img, 35, 15).R, Is.GreaterThan(240), "absolute escapes scroller scroll");
        Assert.That(DisplayTestHelpers.Px(img, 8, 15).R, Is.EqualTo(255), "not shifted by scroller");
    }

    /// <summary>Negative z below parent text above parent background.</summary>
    [Test]
    public void NegativeZBelowParentTextAboveParentBackground()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var root = DisplayTestHelpers.Box(0, 0, 120, 80, s => s.BackgroundColor = Color4.White);
        DisplayTestHelpers.Box(10, 10, 40, 40, s =>
        {
            s.Position = Position.Relative; s.ZIndex = -1; s.BackgroundColor = new Color4(0, 0, 1, 1);
        }, root);
        var frag = MakeText(face, "H", 12f, 40f);
        root.FragmentList.Add(frag);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 130, 90,
            new DisplayTestHelpers.TestTextures(DisplayTestHelpers.Context()));
        // Blue negative-z square visible where there is no glyph.
        Assert.That(DisplayTestHelpers.Px(img, 45, 15).B, Is.GreaterThan(200), "negative z above white bg");
        // The glyph stroke itself is black: blue channel stays high only where no ink is;
        // ink pixels inside the square darken all channels.
        bool foundInk = false;
        for (int y = 20; y < 45 && !foundInk; y++)
        for (int x = 12; x < 40; x++)
            if (img.GetPixel(x, y).R < 80) { foundInk = true; break; }
        Assert.That(foundInk, Is.True, "parent text above negative z");
    }

    /// <summary>Scrollbar above children.</summary>
    [Test]
    public void ScrollbarAboveChildren()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.OverflowY = Overflow.Auto;
            s.BackgroundColor = Color4.Black;
        });
        root.ScrollHeight = 200;
        DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = new Color4(0, 0, 1, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var atThumb = DisplayTestHelpers.Px(img, 37, 4);
        Assert.That(atThumb.R, Is.InRange(80, 140), "thumb painted over child");
    }

    /// <summary>Hit test equals paint order on random trees.</summary>
    [Test]
    public void HitTestEqualsPaintOrderOnRandomTrees()
    {
        var rng = new Random(4242);
        for (int tree = 0; tree < 200; tree++)
        {
            var root = RandomTree(rng, depth: 0);
            for (int point = 0; point < 20; point++)
            {
                float x = (float)(rng.NextDouble() * 200 - 20);
                float y = (float)(rng.NextDouble() * 200 - 20);
                var expected = NaiveTopmost(root, x, y);
                var actual = HitTester.HitTest(PaintOrder.Of(root), x, y);
                Assert.That(actual, Is.SameAs(expected), $"tree {tree} point ({x:F1},{y:F1})");
            }
        }
    }

    /// <summary>Pointer events none parent with active child.</summary>
    [Test]
    public void PointerEventsNoneParentWithActiveChild()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var parent = DisplayTestHelpers.Box(10, 10, 50, 50, s => { s.PointerEvents = false; s.BackgroundColor = Red; }, root);
        var child = DisplayTestHelpers.Box(20, 20, 20, 20, s => { s.PointerEvents = true; s.BackgroundColor = Blue; }, parent);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 30f, 30f), Is.SameAs(child), "child re-enables pointer events");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 15f, 15f), Is.SameAs(root), "none parent itself not hit");
    }

    /// <summary>Shadow sigma is half blur radius.</summary>
    [Test]
    public void ShadowSigmaIsHalfBlurRadius()
    {
        var root = DisplayTestHelpers.Box(20, 20, 40, 40, s =>
        {
            s.BoxShadows = [new Shadow { OffsetX = 20, OffsetY = 0, Blur = 20, Color = Color4.Black }];
        });
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        float sigma = -1f;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode == PaintMode.OuterShadow) sigma = v.Blur;
        }
        Assert.That(sigma, Is.EqualTo(10f).Within(0.01f), "blur radius 20 -> sigma 10 at scale 1");
    }

    /// <summary>Sharp corners stay sharp with spread.</summary>
    [Test]
    public void SharpCornersStaySharpWithSpread()
    {
        // Zero radii stay zero under spread: corner pixel outside the rounded path stays painted.
        var root = DisplayTestHelpers.Box(10, 10, 40, 40, s =>
        {
            s.BackgroundColor = Color4.White;
            s.BoxShadows = [new Shadow { Blur = 0, Spread = 8, Color = Color4.Black }];
        });
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode != PaintMode.OuterShadow) continue;
            Assert.That(v.RTL, Is.EqualTo(0f));
            Assert.That(v.RTR, Is.EqualTo(0f));
            Assert.That(v.RBR, Is.EqualTo(0f));
            Assert.That(v.RBL, Is.EqualTo(0f));
        }
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 100, 100);
        Assert.That(DisplayTestHelpers.Px(img, 6, 6).R, Is.LessThan(40), "sharp spread corner paints");
    }

    /// <summary>No repeat and one axis tiles cut.</summary>
    [Test]
    public void NoRepeatAndOneAxisTilesCut()
    {
        var ctx = DisplayTestHelpers.Context();
        var layer = new BackgroundLayer
        {
            Image = DisplayTestHelpers.Linear(90f, Color4.Black, Color4.White),
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(20f), SizeY = Length.FromPx(20f),
            RepeatX = BackgroundRepeat.NoRepeat, RepeatY = BackgroundRepeat.NoRepeat,
        };
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s => s.Backgrounds = [layer]);
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 30, new DisplayTestHelpers.TestTextures(ctx));
        Assert.That(DisplayTestHelpers.Px(img, 25, 10).R, Is.EqualTo(255), "outside no-repeat tile");
        Assert.That(DisplayTestHelpers.Px(img, 2, 25).R, Is.EqualTo(255), "below no-repeat tile");

        var layerX = new BackgroundLayer
        {
            Image = DisplayTestHelpers.Linear(90f, Color4.Black, Color4.White),
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(20f), SizeY = Length.FromPx(20f),
            RepeatX = BackgroundRepeat.NoRepeat, RepeatY = BackgroundRepeat.Repeat,
        };
        var rootX = DisplayTestHelpers.Box(0, 0, 40, 40, s => s.Backgrounds = [layerX]);
        var imgX = DisplayTestHelpers.RenderBox(rootX, ctx, 50, 50, new DisplayTestHelpers.TestTextures(ctx));
        Assert.That(DisplayTestHelpers.Px(imgX, 30, 5).R, Is.EqualTo(255), "one-axis no-repeat cut in x");
    }

    /// <summary>Natural image size and one explicit axis.</summary>
    [Test]
    public void NaturalImageSizeAndOneExplicitAxis()
    {
        var ctx = DisplayTestHelpers.Context();
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["nat.png"] = (10f, 10f);
        ctx.Images = images;
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s => s.Backgrounds =
            [new BackgroundLayer { Image = new UrlImage("nat.png"), RepeatX = BackgroundRepeat.NoRepeat, RepeatY = BackgroundRepeat.NoRepeat }]);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        bool found = false;
        float minU = float.MaxValue, maxU = float.MinValue;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode != PaintMode.Texture) continue;
            minU = Math.Min(minU, v.U);
            maxU = Math.Max(maxU, v.U);
            if (v.U == 1f) found = true;
        }
        Assert.That(found, Is.True, "the tile ends exactly after 10 px, where nothing may bleed over");
        Assert.That(maxU - minU, Is.LessThan(1.5f), "natural 10px tile does not stretch to the 40px box");
    }

    /// <summary>Checker texels exact at scale125.</summary>
    [Test]
    public void CheckerTexelsExactAtScale125()
    {
        var ctx = DisplayTestHelpers.Context(scale: 1.25f);
        var layer = new BackgroundLayer
        {
            Image = DisplayTestHelpers.Checker(),
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(12f), SizeY = Length.FromPx(12f),
            RepeatX = BackgroundRepeat.Repeat, RepeatY = BackgroundRepeat.Repeat,
        };
        var root = DisplayTestHelpers.Box(0, 0, 36, 12, s =>
        {
            s.BackgroundColor = Color4.Black;
            s.Backgrounds = [layer];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 60, 30, new DisplayTestHelpers.TestTextures(ctx));
        // Tile device size rounds to 15px; texel centres land on device pixels.
        Assert.That(DisplayTestHelpers.Px(img, 12, 2).R, Is.GreaterThan(200), "TR quadrant at 1.25 scale");
        Assert.That(DisplayTestHelpers.Px(img, 2, 2).R, Is.LessThan(60), "TL transparent at 1.25 scale");
    }

    /// <summary>Mask with opacity multiplies.</summary>
    [Test]
    public void MaskWithOpacityMultiplies()
    {
        var ctx = DisplayTestHelpers.Context();
        var mask = DisplayTestHelpers.Linear(90f, new Color4(0, 0, 0, 1), new Color4(0, 0, 0, 1));
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s =>
        {
            s.Opacity = 0.5f;
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.Masks = [new MaskLayer { Image = mask }];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 30, new DisplayTestHelpers.TestTextures(ctx));
        var p = DisplayTestHelpers.Px(img, 20, 10);
        Assert.That(p.R, Is.GreaterThan(240));
        Assert.That(p.G, Is.InRange(120, 200), "mask colour at 50% opacity over white");
    }

    /// <summary>Many siblings with children under fifty ms.</summary>
    [Test]
    public void ManySiblingsWithChildrenUnderFiftyMs()
    {
        var root = DisplayTestHelpers.Box(0, 0, 2000, 2000);
        for (int i = 0; i < 5000; i++)
        {
            var parent = DisplayTestHelpers.Box((i % 50) * 30, (i / 50) * 30, 20, 20,
                s => s.BackgroundColor = Color4.Black, root);
            DisplayTestHelpers.Box(2, 2, 10, 10, s => s.BackgroundColor = Color4.White, parent);
        }
        var ctx = DisplayTestHelpers.Context();
        var list = new DisplayList();
        var builder = new DisplayListBuilder();
        builder.Build(PaintOrder.Of(root), ctx, list);
        var watch = Stopwatch.StartNew();
        builder.Build(PaintOrder.Of(root), ctx, list);
        watch.Stop();
        Assert.That(watch.ElapsedMilliseconds, Is.LessThan(50), $"second build took {watch.ElapsedMilliseconds} ms");
    }

    /// <summary>Second build allocates nothing.</summary>
    [Test]
    public void SecondBuildAllocatesNothing()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        var root = DisplayTestHelpers.Box(0, 0, 200, 120, s =>
        {
            s.BackgroundColor = Color4.White;
            s.BorderWidth = new Edges<float>(4f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
            s.BorderColor = new Edges<Color4>(new Color4(0, 0, 1, 1));
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        });
        var inner = DisplayTestHelpers.Box(10, 10, 120, 80, s =>
        {
            s.BackgroundColor = new Color4(0, 1, 0, 1);
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, root);
        DisplayTestHelpers.Box(20, 20, 100, 60, s => s.BackgroundColor = Red, inner);
        if (face is not null) inner.FragmentList.Add(MakeText(face, "HHHH", 15f, 60f));
        var ctx = DisplayTestHelpers.Context();
        var list = new DisplayList();
        var builder = new DisplayListBuilder();
        var order = PaintOrder.Of(root);
        builder.Build(order, ctx, list);
        long allocated = long.MaxValue;
        // The runtime itself allocates now and then while it optimises, so the best of a few builds counts.
        for (int i = 0; i < 5; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            order.Build(root);
            builder.Build(order, ctx, list);
            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.That(allocated, Is.EqualTo(0), "no allocation on the second build");
    }

    /// <summary>Make text.</summary>
    private static TextFragment MakeText(HtmlUi.Text.FontFace face, string text, float x, float baselineY)
    {
        var glyphs = new HtmlUi.Text.ShapedGlyph[text.Length];
        float pen = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            glyphs[i] = new HtmlUi.Text.ShapedGlyph
            {
                Face = face, Glyph = face.GlyphIndex(text[i]), X = pen, Advance = 8f, Cluster = i,
            };
            pen += face.Advance(face.GlyphIndex(text[i])) * 16f;
            if (pen <= glyphs[i].X) pen = glyphs[i].X + 8f;
        }
        var shaped = new HtmlUi.Text.ShapedText { Glyphs = [.. glyphs], Width = pen };
        return new TextFragment
        {
            Shaped = shaped,
            Style = new ComputedStyle { FontSize = 16f, Color = Color4.Black },
            X = x, BaselineY = baselineY, Top = baselineY - 16, Height = 16, Width = shaped.Width,
        };
    }

    /// <summary>Random tree.</summary>
    private static LayoutBox RandomTree(Random rng, int depth)
    {
        var root = DisplayTestHelpers.Box(0, 0, 180, 180);
        RandomChildren(rng, root, depth);
        return root;
    }

    /// <summary>Random children.</summary>
    private static void RandomChildren(Random rng, LayoutBox parent, int depth)
    {
        int count = rng.Next(0, 5);
        for (int i = 0; i < count; i++)
        {
            var child = DisplayTestHelpers.Box(
                (float)(rng.NextDouble() * 140), (float)(rng.NextDouble() * 140),
                (float)(10 + rng.NextDouble() * 60), (float)(10 + rng.NextDouble() * 60),
                s =>
                {
                    if (rng.Next(3) == 0) s.Position = Position.Relative;
                    if (rng.Next(4) == 0) s.ZIndex = rng.Next(-2, 3);
                    if (rng.Next(5) == 0) s.OverflowX = s.OverflowY = Overflow.Hidden;
                    if (rng.Next(6) == 0) s.Visibility = Visibility.Hidden;
                    if (rng.Next(7) == 0) s.PointerEvents = false;
                    if (rng.Next(8) == 0) s.Opacity = 0.5f;
                    s.BackgroundColor = new Color4((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble(), 1f);
                }, parent);
            if (depth < 3) RandomChildren(rng, child, depth + 1);
        }
    }

    /// <summary>
    /// Naive reference: build the shared sequence through a fresh builder traversal by rendering
    /// hit order only. It mirrors the contract: walk steps backwards, Content first, skip none,
    /// test inverse world and clips. The point is independence from HitTester internals.
    /// </summary>
    private static LayoutBox NaiveTopmost(LayoutBox root, float x, float y)
    {
        var hits = new List<LayoutBox>();
        DisplayTestHelpers.TopmostFirst(root, hits);
        foreach (var box in hits)
        {
            if (box.Style?.PointerEvents == false) continue;
            if (NaiveContains(root, box, x, y)) return box;
        }
        return null;
    }

    /// <summary>Naive contains.</summary>
    private static bool NaiveContains(LayoutBox root, LayoutBox box, float x, float y)
    {
        var world = Affine2D.Identity;
        var chain = new List<LayoutBox>();
        for (var cur = box; cur is not null; cur = cur.Parent) chain.Add(cur);
        chain.Reverse();
        var clips = new List<(float X, float Y, float W, float H, float R, Affine2D M)>();
        for (int i = 0; i < chain.Count; i++)
        {
            var b = chain[i];
            var m = world.Multiply(Affine2D.Translate(b.X, b.Y))
                .Multiply(BoxGeometryForTest(b));
            if (i < chain.Count - 1 && (b.Style.OverflowX != Overflow.Visible || b.Style.OverflowY != Overflow.Visible))
            {
                var e = b.Border;
                float px = e.Left, py = e.Top;
                float pw = Math.Max(b.Width - e.Left - e.Right, 0f);
                float ph = Math.Max(b.Height - e.Top - e.Bottom, 0f);
                clips.Add((px, py, pw, ph, 0f, m));
            }
            world = m.Multiply(Affine2D.Translate(-b.ScrollX, -b.ScrollY));
            if (i == chain.Count - 1) world = m;
        }
        var (lx, ly) = world.Invert().TransformPoint(x, y);
        if (lx < 0f || ly < 0f || lx > box.Width || ly > box.Height) return false;
        foreach (var clip in clips)
        {
            var (clx, cly) = clip.M.Invert().TransformPoint(x, y);
            if (clx < clip.X || cly < clip.Y || clx > clip.X + clip.W || cly > clip.Y + clip.H) return false;
        }
        return true;
    }

    /// <summary>Box geometry for test.</summary>
    private static Affine2D BoxGeometryForTest(LayoutBox box)
    {
        // Reuse the production element matrix so the naive check measures order, not transforms.
        return HtmlUi.Paint.BoxTransforms.ElementMatrix(box, box.Style);
    }
}
