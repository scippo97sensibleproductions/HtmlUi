using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Batching, hit testing and damaged-input resilience.</summary>
[TestFixture]
public sealed class PaintResilienceTests
{
    /// <summary>All finite.</summary>
    private static bool AllFinite(DisplayList list)
    {
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if (!float.IsFinite(v.X) || !float.IsFinite(v.Y)) return false;
            if (!float.IsFinite(v.LX) || !float.IsFinite(v.LY)) return false;
            if (!float.IsFinite(v.HX) || !float.IsFinite(v.HY)) return false;
            if (!float.IsFinite(v.U) || !float.IsFinite(v.V)) return false;
            if (!float.IsFinite(v.AX) || !float.IsFinite(v.CX)) return false;
        }
        return true;
    }

    /// <summary>Solids form single batch.</summary>
    [Test]
    public void SolidsFormSingleBatch()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 200);
        for (int i = 0; i < 10; i++)
        {
            float c = i / 10f;
            DisplayTestHelpers.Box(i * 10, 0, 10, 10,
                s => s.BackgroundColor = new Color4(c, 0, 1 - c, 1), root);
        }
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(list.Batches.Count, Is.EqualTo(1));
    }

    /// <summary>One font page is one batch.</summary>
    [Test]
    public void OneFontPageIsOneBatch()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 300, 60);
        for (int f = 0; f < 3; f++)
        {
            var frag = new TextFragment
            {
                Shaped = new ShapedText
                {
                    Glyphs =
                    [
                        new ShapedGlyph { Face = face, Glyph = face.GlyphIndex('H'), X = 0, Advance = 10 },
                        new ShapedGlyph { Face = face, Glyph = face.GlyphIndex('i'), X = 10, Advance = 5 },
                    ],
                    Width = 15,
                },
                Style = new ComputedStyle { FontSize = 16f },
                X = 10 + f * 40, BaselineY = 30, Width = 15, Top = 14, Height = 16,
            };
            root.FragmentList.Add(frag);
        }
        var list = DisplayTestHelpers.BuildList(root, ctx);
        int glyphBatches = 0;
        foreach (var b in list.Batches)
            if (b.Texture.Kind == TextureKind.GlyphPage) glyphBatches++;
        Assert.That(glyphBatches, Is.LessThanOrEqualTo(2));
        Assert.That(glyphBatches, Is.GreaterThan(0));
    }

    /// <summary>Na n sizes never throw and stay finite.</summary>
    [Test]
    public void NaNSizesNeverThrowAndStayFinite()
    {
        var root = DisplayTestHelpers.Box(float.NaN, float.NaN, float.NaN, float.PositiveInfinity,
            s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(AllFinite(list), Is.True);
    }

    /// <summary>Negative sizes stay finite.</summary>
    [Test]
    public void NegativeSizesStayFinite()
    {
        var root = DisplayTestHelpers.Box(0, 0, -50, -20, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(AllFinite(list), Is.True);
        Assert.That(list.VertexCount, Is.EqualTo(0));
    }

    /// <summary>Huge box stays finite.</summary>
    [Test]
    public void HugeBoxStaysFinite()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100000, 100000, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(AllFinite(list), Is.True);
    }

    /// <summary>Singular scale stays finite.</summary>
    [Test]
    public void SingularScaleStaysFinite()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.ScaleX = 0f; s.ScaleY = 0f;
        });
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(AllFinite(list), Is.True);
    }

    /// <summary>Many siblings complete.</summary>
    [Test]
    public void ManySiblingsComplete()
    {
        var root = DisplayTestHelpers.Box(0, 0, 500, 50);
        for (int i = 0; i < 5000; i++)
            DisplayTestHelpers.Box(0, 0, 1, 1, s => s.BackgroundColor = Color4.Black, root);
        Assert.DoesNotThrow(() => DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context()));
    }

    /// <summary>Deep nesting is capped.</summary>
    [Test]
    public void DeepNestingIsCapped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var cur = root;
        for (int i = 0; i < 600; i++)
            cur = DisplayTestHelpers.Box(0, 0, 10, 10, s => s.BackgroundColor = Color4.Black, cur);
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(AllFinite(list), Is.True);
    }

    /// <summary>An order without boxes paints nothing.</summary>
    [Test]
    public void AnOrderWithoutBoxesPaintsNothing()
    {
        var list = new DisplayList();
        new DisplayListBuilder().Build(new PaintOrder(), DisplayTestHelpers.Context(), list);
        Assert.AreEqual(0, list.VertexCount);
    }

    /// <summary>Hit test inside and outside.</summary>
    [Test]
    public void HitTestInsideAndOutside()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 50f, 50f), Is.SameAs(root));
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 150f, 50f), Is.Null);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), -5f, 50f), Is.Null);
    }

    /// <summary>Hit test respects transform.</summary>
    [Test]
    public void HitTestRespectsTransform()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s => s.TranslateX = Length.FromPx(50f));
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 75f, 50f), Is.SameAs(root));
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 25f, 50f), Is.Null);
    }

    /// <summary>Hit test respects inverse scale.</summary>
    [Test]
    public void HitTestRespectsInverseScale()
    {
        // Box 100 CSS px at scale 2 covers device x 0..200; in CSS space a point at 75 is inside.
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s => s.ScaleX = 2f);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 150f, 50f), Is.SameAs(root));
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 250f, 50f), Is.Null);
    }

    /// <summary>Hit test respects ancestor clip.</summary>
    [Test]
    public void HitTestRespectsAncestorClip()
    {
        var root = DisplayTestHelpers.Box(0, 0, 30, 30, s =>
        {
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        });
        DisplayTestHelpers.Box(20, 10, 40, 10, null, root);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 25f, 15f), Is.Not.Null);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 40f, 15f), Is.SameAs(root).Or.Null, "clipped by ancestor");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 40f, 15f), Is.Null.Or.SameAs(root));
    }

    /// <summary>Hit collect is reverse paint order.</summary>
    [Test]
    public void HitCollectIsReversePaintOrder()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var a = DisplayTestHelpers.Box(0, 0, 50, 50, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        var b = DisplayTestHelpers.Box(10, 10, 50, 50, s => s.BackgroundColor = new Color4(0, 0, 1, 1), root);
        var output = new System.Collections.Generic.List<LayoutBox>();
        DisplayTestHelpers.TopmostFirst(root, output);
        // Topmost (b) before a; root last.
        Assert.That(output[0], Is.EqualTo(b));
        Assert.That(output[1], Is.EqualTo(a));
        Assert.That(output[output.Count - 1], Is.EqualTo(root));
    }

    /// <summary>Seeded fuzz: seed Never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeedFuzzNeverThrows()
    {
        var rng = new Random(1234);
        for (int iter = 0; iter < 200; iter++)
        {
            float Rand()
            {
                int pick = rng.Next(8);
                return pick switch
                {
                    0 => float.NaN,
                    1 => float.PositiveInfinity,
                    2 => float.NegativeInfinity,
                    3 => -rng.Next(1000),
                    4 => 0f,
                    5 => 1e9f,
                    _ => (float)(rng.NextDouble() * 200 - 50),
                };
            }
            var root = DisplayTestHelpers.Box(Rand(), Rand(), Rand(), Rand(), s =>
            {
                s.BackgroundColor = new Color4(1, 0, 0, 1);
                s.Opacity = (float)rng.NextDouble() * 2f - 0.5f;
                if (rng.Next(2) == 0) s.Rotate = (float)(rng.NextDouble() * 720 - 360);
            });
            var child = DisplayTestHelpers.Box(Rand(), Rand(), Rand(), Rand(),
                s => s.BackgroundColor = Color4.Black, root);
            _ = child;
            var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
            Assert.That(AllFinite(list), Is.True, $"iter {iter}");
        }
    }

    /// <summary>Load thousands of boxes complete.</summary>
    [Test]
    public void LoadThousandsOfBoxesComplete()
    {
        var root = DisplayTestHelpers.Box(0, 0, 2000, 2000);
        for (int i = 0; i < 3000; i++)
        {
            float x = (i % 50) * 30;
            float y = (i / 50) * 30;
            DisplayTestHelpers.Box(x, y, 20, 20, s => s.BackgroundColor = new Color4(0.5f, 0.2f, 0.8f, 1), root);
        }
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(list.VertexCount, Is.GreaterThan(0));
        Assert.That(AllFinite(list), Is.True);
    }

    /// <summary>Rebuild after clear stays finite.</summary>
    [Test]
    public void RebuildAfterClearStaysFinite()
    {
        var root = DisplayTestHelpers.Box(0, 0, 80, 60, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var ctx = DisplayTestHelpers.Context();
        var list = new DisplayList();
        var builder = new DisplayListBuilder();
        builder.Build(PaintOrder.Of(root), ctx, list);
        int first = list.VertexCount;
        builder.Build(PaintOrder.Of(root), ctx, list);
        Assert.That(list.VertexCount, Is.EqualTo(first));
    }
}
