using System.Linq;
using System.Collections.Immutable;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Tests.Css.Properties;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>clip-path painting and hit testing: triangles, concave polygons, subtree and overflow.</summary>
[TestFixture]
internal sealed class ClipPathPaintTests
{
    /// <summary>Opaque red.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f);
    /// <summary>Opaque blue.</summary>
    private static readonly Color4 Blue = new(0f, 0f, 1f, 1f);

    /// <summary>A clip path with resolved points as CSS lengths (px here).</summary>
    private static ClipPathValue Polygon(params (float X, float Y)[] points)
    {
        var list = new ClipPathPoint[points.Length];
        for (int i = 0; i < points.Length; i++)
            list[i] = new ClipPathPoint(Length.FromPx(points[i].X), Length.FromPx(points[i].Y));
        return new ClipPathValue([.. list]);
    }

    /// <summary>A right triangle covering the left half of a 100x100 box at the origin.</summary>
    private static ClipPathValue RightTriangle() => Polygon((0f, 0f), (100f, 100f), (0f, 100f));

    /// <summary>A rendered triangle shows its background inside and nothing outside.</summary>
    [Test]
    public void TriangleBackgroundShowsInsideOnly()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.BackgroundColor = Red;
            s.ClipPath = RightTriangle();
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 120);
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).R, Is.GreaterThan(240), "inside the triangle");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).R, Is.EqualTo(255), "outside shows the white backdrop");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).G, Is.EqualTo(255));
    }

    /// <summary>Boxes of one size whose polygons start at the same point still keep their own shapes.</summary>
    [Test]
    public void PolygonsThatStartAlikeKeepTheirOwnShape()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 100);
        DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.BackgroundColor = Red; s.ClipPath = RightTriangle(); }, parent: root);
        DisplayTestHelpers.Box(100, 0, 100, 100, s => { s.BackgroundColor = Red; s.ClipPath = Polygon((0f, 0f), (100f, 0f), (100f, 100f)); }, parent: root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 200, 100);
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).G, Is.LessThan(15), "first: lower left");
        Assert.That(DisplayTestHelpers.Px(img, 180, 20).G, Is.LessThan(15), "second: upper right");
        Assert.That(DisplayTestHelpers.Px(img, 120, 80).G, Is.EqualTo(255), "second: lower left stays empty");
    }

    /// <summary>Percentage points resolve against the border box.</summary>
    [Test]
    public void PercentPointsResolveAgainstTheBorderBox()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 50, s =>
        {
            s.BackgroundColor = Red;
            s.ClipPath = new ClipPathValue([
                new ClipPathPoint(Length.FromPercent(0f), Length.FromPercent(0f)),
                new ClipPathPoint(Length.FromPercent(100f), Length.FromPercent(100f)),
                new ClipPathPoint(Length.FromPercent(0f), Length.FromPercent(100f)),
            ]);
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 80);
        // Hypotenuse from (0,0) to (100,50): below-left is inside.
        Assert.That(DisplayTestHelpers.Px(img, 10, 40).R, Is.GreaterThan(240), "inside");
        Assert.That(DisplayTestHelpers.Px(img, 90, 5).R, Is.EqualTo(255), "outside");
    }

    /// <summary>A concave arrow polygon paints its notch empty.</summary>
    [Test]
    public void ConcavePolygonNotchStaysEmpty()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.BackgroundColor = Red;
            // Arrow/chevron: a square with a triangular bite taken out of the right side.
            s.ClipPath = Polygon((0f, 0f), (100f, 0f), (60f, 50f), (100f, 100f), (0f, 100f));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 120);
        Assert.That(DisplayTestHelpers.Px(img, 20, 50).R, Is.GreaterThan(240), "left body inside");
        Assert.That(DisplayTestHelpers.Px(img, 90, 50).R, Is.EqualTo(255), "the notch is empty");
        Assert.That(DisplayTestHelpers.Px(img, 90, 10).R, Is.GreaterThan(240), "top right inside");
        Assert.That(DisplayTestHelpers.Px(img, 90, 90).R, Is.GreaterThan(240), "bottom right inside");
    }

    /// <summary>Points outside the border box (negative coords) extend the shape past the box.</summary>
    [Test]
    public void PointsOutsideTheBoxStillClip()
    {
        var root = DisplayTestHelpers.Box(10, 10, 100, 100, s =>
        {
            s.BackgroundColor = Red;
            s.ClipPath = Polygon((-20f, -20f), (120f, -20f), (-20f, 120f));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 140, 140);
        // Inside the extended triangle but outside the box itself: still nothing (the box has no
        // paint there); inside both: red.
        Assert.That(DisplayTestHelpers.Px(img, 20, 20).R, Is.GreaterThan(240), "inside");
        Assert.That(DisplayTestHelpers.Px(img, 100, 100).R, Is.EqualTo(255), "outside the triangle");
    }

    /// <summary>The whole subtree is clipped, including a child sticking out of the polygon.</summary>
    [Test]
    public void SubtreeIsClipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 200);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        DisplayTestHelpers.Box(0, 0, 100, 100, s => s.BackgroundColor = Blue, framed);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 220, 220);
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).B, Is.GreaterThan(240), "inside: child blue");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).B, Is.EqualTo(255), "outside: white backdrop");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).R, Is.EqualTo(255));
    }

    /// <summary>A clip-path on an ancestor still cuts a descendant, even a positioned one.</summary>
    [Test]
    public void AncestorClipCutsDescendant()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 200);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.Position = Position.Absolute; s.BackgroundColor = Blue; }, framed);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 220, 220);
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).B, Is.GreaterThan(240), "inside");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).B, Is.EqualTo(255), "outside");
    }

    /// <summary>clip-path composes with overflow: hidden on the same box.</summary>
    [Test]
    public void ClipPathAndOverflowCompose()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 200);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.OverflowX = Overflow.Hidden;
            s.OverflowY = Overflow.Hidden;
            s.ClipPath = RightTriangle();
        }, root);
        DisplayTestHelpers.Box(0, 0, 200, 200, s => s.BackgroundColor = Blue, framed);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 220, 220);
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).B, Is.GreaterThan(240), "inside both");
        Assert.That(DisplayTestHelpers.Px(img, 80, 20).B, Is.EqualTo(255), "outside the triangle");
        Assert.That(DisplayTestHelpers.Px(img, 150, 150).B, Is.EqualTo(255), "outside the overflow box");
    }

    /// <summary>
    /// A clip-path parent around an overflow:hidden child: the child's own rect clip stays
    /// innermost in the shader while the parent's polygon cuts on the CPU. The pieces must stay
    /// separate: the empty notch of the arrow and the area outside the triangle stay empty,
    /// while the body and the arrow's arms are filled.
    /// </summary>
    [Test]
    public void PolygonParentAroundOverflowChild()
    {
        var root = DisplayTestHelpers.Box(0, 0, 240, 240);
        var framed = DisplayTestHelpers.Box(10, 10, 100, 100, s =>
        {
            // Arrow/chevron with a triangular notch on the right side.
            s.ClipPath = Polygon((0f, 0f), (100f, 0f), (60f, 50f), (100f, 100f), (0f, 100f));
        }, root);
        var scroller = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.OverflowX = Overflow.Hidden;
            s.OverflowY = Overflow.Hidden;
        }, framed);
        DisplayTestHelpers.Box(0, 0, 300, 300, s => s.BackgroundColor = Blue, scroller);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 260, 260);
        // Inside the polygon body and its top/bottom arms: filled blue.
        Assert.That(DisplayTestHelpers.Px(img, 30, 60).B, Is.GreaterThan(240), "left body inside");
        Assert.That(DisplayTestHelpers.Px(img, 100, 20).B, Is.GreaterThan(240), "top arm inside");
        Assert.That(DisplayTestHelpers.Px(img, 100, 100).B, Is.GreaterThan(240), "bottom arm inside");
        // The notch (inside the overflow box, outside the polygon) and outside the overflow box: empty.
        Assert.That(DisplayTestHelpers.Px(img, 100, 60).B, Is.EqualTo(255), "the notch stays empty");
        Assert.That(DisplayTestHelpers.Px(img, 150, 150).B, Is.EqualTo(255), "outside the overflow box");
    }

    /// <summary>
    /// Two nested clip-paths: the inner triangle must cut the outer arrow's notch correctly and
    /// the outer must cut the inner's overhang. Filled and empty pixels on both sides.
    /// </summary>
    [Test]
    public void TwoNestedClipPaths()
    {
        var root = DisplayTestHelpers.Box(0, 0, 300, 300);
        var outer = DisplayTestHelpers.Box(0, 0, 200, 200, s =>
        {
            // Arrow/chevron, notch on the right.
            s.ClipPath = Polygon((0f, 0f), (200f, 0f), (120f, 100f), (200f, 200f), (0f, 200f));
        }, root);
        var inner = DisplayTestHelpers.Box(0, 0, 200, 200, s =>
        {
            // Right triangle below-left of the diagonal from (200,0) to (0,200).
            s.ClipPath = Polygon((200f, 0f), (0f, 200f), (0f, 0f));
        }, outer);
        DisplayTestHelpers.Box(0, 0, 200, 200, s => s.BackgroundColor = Blue, inner);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 320, 320);
        // Inside both shapes: blue.
        Assert.That(DisplayTestHelpers.Px(img, 30, 50).B, Is.GreaterThan(240), "left body inside both");
        Assert.That(DisplayTestHelpers.Px(img, 150, 180).B, Is.GreaterThan(240), "bottom arm inside both");
        // Inside the outer arrow's arm but outside the inner triangle: empty.
        Assert.That(DisplayTestHelpers.Px(img, 180, 20).B, Is.EqualTo(255), "top arm outside the inner triangle");
        // Inside the inner triangle but outside the outer arrow's notch: empty.
        Assert.That(DisplayTestHelpers.Px(img, 180, 100).B, Is.EqualTo(255), "notch outside the outer arrow");
        Assert.That(DisplayTestHelpers.Px(img, 180, 100).R, Is.EqualTo(255));
        // Outside both: empty.
        Assert.That(DisplayTestHelpers.Px(img, 240, 240).B, Is.EqualTo(255), "outside the boxes");
    }

    /// <summary>
    /// An absolute child keeps its normal containing block (the positioned ancestor, not the
    /// clip-path ancestor) but is still clipped by the clip-path: it paints where the polygon
    /// covers it and is cut where the polygon does not. The clip frame scrolls, so a containing
    /// block there would shift the child; escaping the scroll proves it is not one.
    /// </summary>
    [Test]
    public void AbsoluteChildKeepsPositionAndIsClipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 400, 400);
        var cb = DisplayTestHelpers.Box(0, 0, 300, 300, s => { s.Position = Position.Relative; }, root);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, cb);
        framed.ScrollX = 25;
        var child = DisplayTestHelpers.Box(40, 40, 60, 60, s =>
        {
            s.Position = Position.Absolute;
            s.BackgroundColor = Blue;
        }, framed);
        Assert.That(ContainingBlockRules.ForAbsolute(framed), Is.False, "clip-path does not make a containing block");
        Assert.That(ContainingBlockRules.ForFixed(framed), Is.False, "clip-path does not trap fixed boxes");
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 420, 420);
        // The child sits at page (40..100, 40..100) against cb, its scroll undone: inside the
        // polygon here, blue. (Against the frame it would sit 25px left and miss this point.)
        Assert.That(DisplayTestHelpers.Px(img, 90, 90).B, Is.GreaterThan(240), "inside the polygon at the unmoved position");
        Assert.That(DisplayTestHelpers.Px(img, 50, 80).B, Is.GreaterThan(240), "left part inside the polygon");
        // Outside the polygon (above the diagonal) the child is cut even though it covers it.
        Assert.That(DisplayTestHelpers.Px(img, 80, 50).B, Is.EqualTo(255), "outside the polygon the child is cut");
        // Left of the unmoved child nothing paints.
        Assert.That(DisplayTestHelpers.Px(img, 20, 90).B, Is.EqualTo(255), "not shifted by the frame scroll");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 50f, 80f), Is.SameAs(child), "hit inside the polygon");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 80f, 50f), Is.SameAs(cb), "miss outside the polygon");
    }

    /// <summary>
    /// A fixed child keeps the viewport containing block (not the clip-path ancestor) yet is
    /// still clipped by the ancestor's clip-path, escaping any overflow clip in between. The
    /// frame scrolls, so trapping the fixed box there would shift it.
    /// </summary>
    [Test]
    public void FixedChildKeepsPositionAndIsClipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 400, 400);
        var framed = DisplayTestHelpers.Box(30, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        framed.ScrollX = 25;
        var child = DisplayTestHelpers.Box(40, 40, 60, 60, s =>
        {
            s.Position = Position.Fixed;
            s.BackgroundColor = Blue;
        }, framed);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 420, 420);
        // Fixed against the root: the child sits at page (70..130, 40..100) with the frame
        // scroll undone. Inside the polygon (page x-30 &lt;= y) it paints...
        Assert.That(DisplayTestHelpers.Px(img, 100, 90).B, Is.GreaterThan(240), "inside the polygon at the fixed position");
        // ...outside the polygon it is cut...
        Assert.That(DisplayTestHelpers.Px(img, 120, 50).B, Is.EqualTo(255), "outside the polygon the fixed child is cut");
        // ...and left of the unmoved child nothing paints (a trapped child would sit 25px left).
        Assert.That(DisplayTestHelpers.Px(img, 60, 90).B, Is.EqualTo(255), "not shifted by the frame scroll");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 100f, 90f), Is.SameAs(child), "hit inside the polygon");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 120f, 50f), Is.Not.SameAs(child), "miss outside the polygon");
    }

    /// <summary>clip-path creates a stacking context: a high z-index inside cannot escape past a later sibling.</summary>
    [Test]
    public void ClipPathCreatesStackingContext()
    {
        var root = DisplayTestHelpers.Box(0, 0, 300, 300);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.Position = Position.Relative;
            s.ZIndex = 10;
            s.BackgroundColor = Blue;
        }, framed);
        // Later sibling in the root context with z-index 5: wins only if the clip-path trapped
        // the inner z=10 inside its own context.
        DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.Position = Position.Relative;
            s.ZIndex = 5;
            s.BackgroundColor = Red;
        }, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 320, 320);
        // Opaque red over the blue: red channel full, blue channel gone.
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).R, Is.GreaterThan(240), "sibling z=5 wins over the trapped z=10");
        Assert.That(DisplayTestHelpers.Px(img, 20, 80).B, Is.EqualTo(0), "no blue left on top");
    }

    /// <summary>The element's own border is cut by its clip-path.</summary>
    [Test]
    public void OwnBorderIsClipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.BorderWidth = new Edges<float>(10f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
            s.BorderColor = new Edges<Color4>(Blue);
            s.ClipPath = RightTriangle();
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 120);
        Assert.That(DisplayTestHelpers.Px(img, 5, 50).B, Is.GreaterThan(240), "left border inside");
        Assert.That(DisplayTestHelpers.Px(img, 95, 5).B, Is.EqualTo(255), "top border outside the triangle");
    }

    /// <summary>A transformed (rotated) clipped box still cuts correctly.</summary>
    [Test]
    public void RotatedBoxIsClipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 300, 300);
        DisplayTestHelpers.Box(100, 100, 100, 100, s =>
        {
            s.Rotate = 45f;
            s.BackgroundColor = Red;
            s.ClipPath = RightTriangle();
        }, root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 320, 320);
        // The unrotated triangle's inside corner (bottom-left) now points down-left.
        Assert.That(DisplayTestHelpers.Px(img, 150, 220).R, Is.GreaterThan(240), "inside the rotated triangle");
        Assert.That(DisplayTestHelpers.Px(img, 150, 80).R, Is.EqualTo(255), "outside");
    }

    /// <summary>clip-path: none paints the whole box.</summary>
    [Test]
    public void NonePaintsEverything()
    {
        var root = DisplayTestHelpers.Box(0, 0, 100, 100, s =>
        {
            s.BackgroundColor = Red;
            s.ClipPath = ClipPathValue.None;
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 120, 120);
        Assert.That(DisplayTestHelpers.Px(img, 90, 10).R, Is.GreaterThan(240));
    }

    /// <summary>Pointer hits outside the polygon miss; inside hits land.</summary>
    [Test]
    public void HitTestRespectsThePolygon()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 200);
        var framed = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 20f, 80f), Is.SameAs(framed), "inside the triangle");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 80f, 20f), Is.SameAs(root), "outside the triangle falls through");
    }

    /// <summary>clip-path is not inherited, but the parent's polygon still clips its whole subtree.</summary>
    [Test]
    public void ClipPathIsNotInherited()
    {
        var root = DisplayTestHelpers.Box(0, 0, 300, 300);
        var parent = DisplayTestHelpers.Box(0, 0, 100, 100, s => { s.ClipPath = RightTriangle(); }, root);
        var child = DisplayTestHelpers.Box(20, 60, 20, 20, s => s.BackgroundColor = Blue, parent);
        // The child's own value stays none (the property is not inherited) ...
        Assert.That(child.Style.ClipPath.IsNone, Is.True, "child does not inherit the shape");
        // ... yet the parent's polygon clips it: inside hits, outside falls through to the root.
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 30f, 70f), Is.SameAs(child), "inside the polygon");
        Assert.That(HitTester.HitTest(PaintOrder.Of(root), 80f, 20f), Is.SameAs(root), "outside the polygon");
    }

    /// <summary>Changing the clip path from CSS (:hover-style value swap) repaints.</summary>
    [Test]
    public void ClipPathChangeRepaints()
    {
        var s1 = PropertyCases.Apply("clip-path", "polygon(0 0, 100px 100px, 0 100px)");
        var s2 = PropertyCases.Apply("clip-path", "none");
        Assert.IsFalse(PropertyTable.Longhands.Single(l => l.Name == "clip-path").AreEqual(s1, s2), "a change is detected");
        Assert.AreEqual(DirtyKind.Paint, PropertyTable.Longhands.Single(l => l.Name == "clip-path").Affects);
    }
}
