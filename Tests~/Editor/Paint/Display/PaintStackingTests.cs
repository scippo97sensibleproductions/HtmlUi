using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Stacking order, transform geometry and clip behaviour.</summary>
[TestFixture]
internal sealed class PaintStackingTests
{
    /// <summary>Later sibling paints above.</summary>
    [Test]
    public void LaterSiblingPaintsAbove()
    {
        var root = DisplayTestHelpers.Box(0, 0, 60, 60);
        DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = new Color4(0, 0, 1, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 70, 70);
        Assert.That(DisplayTestHelpers.Px(img, 20, 20).B, Is.GreaterThan(240));
    }

    /// <summary>Negative z behind in flow.</summary>
    [Test]
    public void NegativeZBehindInFlow()
    {
        var root = DisplayTestHelpers.Box(0, 0, 60, 60);
        DisplayTestHelpers.Box(10, 10, 40, 40, s => { s.Position = Position.Relative; s.ZIndex = -1; s.BackgroundColor = new Color4(1, 0, 0, 1); }, root);
        DisplayTestHelpers.Box(10, 10, 40, 40, s => { s.BackgroundColor = new Color4(0, 0, 1, 1); }, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 70, 70);
        Assert.That(DisplayTestHelpers.Px(img, 30, 30).B, Is.GreaterThan(240));
    }

    /// <summary>Positive z above.</summary>
    [Test]
    public void PositiveZAbove()
    {
        var root = DisplayTestHelpers.Box(0, 0, 60, 60);
        DisplayTestHelpers.Box(10, 10, 40, 40, s => { s.BackgroundColor = new Color4(0, 0, 1, 1); }, root);
        DisplayTestHelpers.Box(10, 10, 40, 40, s => { s.Position = Position.Relative; s.ZIndex = 5; s.BackgroundColor = new Color4(1, 0, 0, 1); }, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 70, 70);
        Assert.That(DisplayTestHelpers.Px(img, 30, 30).R, Is.GreaterThan(240));
    }

    /// <summary>Overflow hidden clips child.</summary>
    [Test]
    public void OverflowHiddenClipsChild()
    {
        var root = DisplayTestHelpers.Box(0, 0, 30, 30, s =>
        {
            s.OverflowX = Overflow.Hidden;
            s.OverflowY = Overflow.Hidden;
            s.BackgroundColor = Color4.Transparent;
        });
        DisplayTestHelpers.Box(20, 10, 40, 10, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 80, 50);
        Assert.That(DisplayTestHelpers.Px(img, 25, 15).R, Is.GreaterThan(240), "inside clip paints");
        Assert.That(DisplayTestHelpers.Px(img, 40, 15).R, Is.EqualTo(255), "outside clip white");
    }

    /// <summary>Overflow visible does not clip.</summary>
    [Test]
    public void OverflowVisibleDoesNotClip()
    {
        var root = DisplayTestHelpers.Box(0, 0, 30, 30);
        DisplayTestHelpers.Box(20, 10, 40, 10, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 80, 50);
        Assert.That(DisplayTestHelpers.Px(img, 40, 15).R, Is.GreaterThan(240));
    }

    /// <summary>Nested clips intersect.</summary>
    [Test]
    public void NestedClipsIntersect()
    {
        var outer = DisplayTestHelpers.Box(0, 0, 40, 40, s => { s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden; });
        var inner = DisplayTestHelpers.Box(10, 10, 40, 40, s => { s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden; }, outer);
        DisplayTestHelpers.Box(0, 0, 60, 10, s => s.BackgroundColor = new Color4(1, 0, 0, 1), inner);
        var img = DisplayTestHelpers.RenderBox(outer, DisplayTestHelpers.Context(), 80, 70);
        Assert.That(DisplayTestHelpers.Px(img, 15, 15).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 45, 15).R, Is.EqualTo(255), "beyond outer clip");
        Assert.That(DisplayTestHelpers.Px(img, 35, 15).R, Is.GreaterThan(240));
    }

    /// <summary>Scroll shifts children.</summary>
    [Test]
    public void ScrollShiftsChildren()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        });
        root.ScrollX = 20;
        DisplayTestHelpers.Box(20, 10, 20, 10, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 50);
        // Child at content x=20 with scroll 20 appears at device x=0.
        Assert.That(DisplayTestHelpers.Px(img, 5, 15).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 35, 15).R, Is.EqualTo(255));
    }

    /// <summary>Scrollbar thumb shows for scrollable content.</summary>
    [Test]
    public void ScrollbarThumbShowsForScrollableContent()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.OverflowY = Overflow.Auto;
            s.BackgroundColor = Color4.White;
        });
        root.ScrollHeight = 200;
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        // Thumb inside right edge: grayish (40% white over white box is invisible) - use dark box.
        var root2 = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.OverflowY = Overflow.Auto;
            s.BackgroundColor = Color4.Black;
        });
        root2.ScrollHeight = 200;
        var img2 = DisplayTestHelpers.RenderBox(root2, DisplayTestHelpers.Context(), 50, 50);
        var thumb = DisplayTestHelpers.Px(img2, 37, 4);
        Assert.That(thumb.R, Is.InRange(80, 140), "40% white thumb over black");
        var track = DisplayTestHelpers.Px(img2, 37, 35);
        Assert.That(track.R, Is.LessThan(20));
        _ = img;
    }

    /// <summary>Translate property moves box.</summary>
    [Test]
    public void TranslatePropertyMovesBox()
    {
        var root = DisplayTestHelpers.Box(0, 0, 20, 20, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.TranslateX = Length.FromPx(30f);
            s.TranslateY = Length.FromPx(5f);
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 80, 50);
        Assert.That(DisplayTestHelpers.Px(img, 40, 15).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 10, 10).R, Is.EqualTo(255));
    }

    /// <summary>Percent translate uses border box.</summary>
    [Test]
    public void PercentTranslateUsesBorderBox()
    {
        // 40x20 box, translate 50% -> +20 in x, +10 in y (different x/y expose axis swaps).
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.TranslateX = Length.FromPercent(50f);
            s.TranslateY = Length.FromPercent(50f);
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 90, 50);
        Assert.That(DisplayTestHelpers.Px(img, 30, 15).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 10, 5).R, Is.EqualTo(255));
    }

    /// <summary>Rotate90 moves corners.</summary>
    [Test]
    public void Rotate90MovesCorners()
    {
        // 40x20 box rotated 90deg about centre: occupies x 10..30, y -10..30 relative.
        var root = DisplayTestHelpers.Box(20, 20, 40, 20, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.Rotate = 90f;
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 90, 70);
        Assert.That(DisplayTestHelpers.Px(img, 40, 15).R, Is.GreaterThan(240), "rotated top arm");
        Assert.That(DisplayTestHelpers.Px(img, 25, 30).R, Is.EqualTo(255), "old corner now empty");
    }

    /// <summary>Scale property zooms.</summary>
    [Test]
    public void ScalePropertyZooms()
    {
        var root = DisplayTestHelpers.Box(0, 0, 20, 20, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.ScaleX = 2f; s.ScaleY = 2f;
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 70, 70);
        // Centre-origin scale: box grows to cover -10..30 in both axes.
        Assert.That(DisplayTestHelpers.Px(img, 25, 25).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 35, 35).R, Is.EqualTo(255));
    }

    /// <summary>Skew x moves top right in y down.</summary>
    [Test]
    public void SkewXMovesTopRightInYDown()
    {
        // skewX(-10deg): tan(-10deg) = -0.176. Top edge (y=0, origin at centre y=20):
        // x' = x + tan * (y - 20) = x + (-0.176)*(-20) = x + 3.53. Top shifts right.
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.Transform = [new SkewFunction(-10f, 0f)];
            s.TransformOriginX = Length.FromPercent(50f);
            s.TransformOriginY = Length.FromPercent(50f);
        });
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        // Find vertex nearest the old top-left corner (0,0): skewed x should be +3.5.
        float bestX = float.MaxValue;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if (v.Y < 2f && v.X > 0f && v.X < bestX) bestX = v.X;
        }
        Assert.That(bestX, Is.InRange(2.5f, 4.5f));
    }

    /// <summary>Absolute child escapes ancestor clip outside containing block.</summary>
    [Test]
    public void AbsoluteChildEscapesAncestorClipOutsideContainingBlock()
    {
        // Outer (positioned, clipping) contains inner static clipping box; absolute child of
        // inner whose containing block is outer must not be clipped by inner's clip.
        var root = DisplayTestHelpers.Box(0, 0, 100, 100);
        var outer = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, root);
        var inner = DisplayTestHelpers.Box(10, 10, 20, 20, s =>
        {
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, outer);
        DisplayTestHelpers.Box(10, 10, 10, 10, s =>
        {
            s.Position = Position.Absolute;
            s.BackgroundColor = new Color4(1, 0, 0, 1);
        }, inner);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 120);
        // Absolute child at parent-relative (20,20) -> device (20,20)... inner clip is x 10..30,
        // child spans 20..30 inside it anyway; use a point beyond inner clip:
        // child is at inner+(10,10) = (20,20) size 10 => device 20..30, inside inner clip.
        // To expose escape, place child beyond inner box:
        var r2 = DisplayTestHelpers.Box(0, 0, 100, 100);
        var o2 = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.Position = Position.Relative;
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, r2);
        var i2 = DisplayTestHelpers.Box(10, 10, 20, 20, s =>
        {
            s.OverflowX = Overflow.Hidden; s.OverflowY = Overflow.Hidden;
        }, o2);
        DisplayTestHelpers.Box(30, 10, 10, 10, s =>
        {
            s.Position = Position.Absolute;
            s.BackgroundColor = new Color4(1, 0, 0, 1);
        }, i2);
        var img2 = DisplayTestHelpers.RenderBox(r2, DisplayTestHelpers.Context(), 120, 120);
        // Device x = 10 + 30 = 40, beyond inner clip (10..30) but inside outer (0..100).
        Assert.That(DisplayTestHelpers.Px(img2, 45, 25).R, Is.GreaterThan(240), "escaped inner clip");
        _ = img;
    }

    /// <summary>Every corner clips with its own radius.</summary>
    [Test]
    public void EveryCornerClipsWithItsOwnRadius()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.OverflowX = s.OverflowY = Overflow.Hidden;
            s.BorderRadius = new Corners<Length>(Length.FromPx(20), Length.FromPx(0), Length.FromPx(0), Length.FromPx(0));
        });
        DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = Color4.Black, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 40, 40);
        Assert.That(DisplayTestHelpers.Px(img, 3, 3).R, Is.EqualTo(255), "round corner");
        Assert.That(DisplayTestHelpers.Px(img, 39, 0).R, Is.EqualTo(0), "sharp corner");
        Assert.That(DisplayTestHelpers.Px(img, 39, 39).R, Is.EqualTo(0), "sharp corner");
    }
}
