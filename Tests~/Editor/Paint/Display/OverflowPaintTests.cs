using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;
using static HtmlUi.Tests.Paint.Display.DisplayTestHelpers;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Overflow cuts what is inside a box, never the box's own border, shadow and outline.</summary>
internal sealed class OverflowPaintTests
{
    private static readonly Color4 Blue = new(0f, 0f, 1f, 1f);
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f);

    /// <summary>A 100 px box with a blue 10 px border at 50,50 that cuts its content.</summary>
    private static LayoutBox Framed(LayoutBox parent, Action<ComputedStyle> style = null) => Box(50, 50, 100, 100, s =>
    {
        s.OverflowX = s.OverflowY = Overflow.Hidden;
        s.BorderWidth = new Edges<float>(10f);
        s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
        s.BorderColor = new Edges<Color4>(Blue);
        style?.Invoke(s);
    }, parent);

    private static void Fill(LayoutBox parent) => Box(-50, -50, 300, 300, s => s.BackgroundColor = Red, parent);

    private static (byte R, byte G, byte B) At(LayoutBox root, int x, int y)
    {
        var (r, g, b, _) = Px(RenderBox(root, Context(), 200, 200), x, y);
        return (r, g, b);
    }

    [Test] public void TheBorderIsWholeAndTheContentIsCut()
    {
        var root = Box(0, 0, 200, 200);
        Fill(Framed(root));
        foreach (var (x, y) in new[] { (52, 100), (147, 100), (100, 52), (100, 147) })
            Assert.AreEqual((0, 0, 255), At(root, x, y), $"border at {x},{y}");
        Assert.AreEqual((255, 0, 0), At(root, 62, 100));
        Assert.AreEqual((255, 255, 255), At(root, 45, 100));
    }

    [Test] public void RoundCornersCutTheContentInsideTheBorder()
    {
        var root = Box(0, 0, 200, 200);
        Fill(Framed(root, s => s.BorderRadius = new Corners<Length>(Length.FromPx(30f))));
        Assert.AreEqual((255, 255, 255), At(root, 52, 52), "outside the corner");
        Assert.AreEqual((0, 0, 255), At(root, 62, 62), "on the ring of the corner");
        Assert.AreEqual((255, 0, 0), At(root, 72, 72));
    }

    [Test] public void ShadowAndOutlineAreOutsideTheBox()
    {
        var root = Box(0, 0, 200, 200);
        Framed(root, s => s.BoxShadows = [new Shadow { OffsetX = 20f, Color = Red }]);
        Assert.AreEqual((255, 0, 0), At(root, 160, 100));

        root = Box(0, 0, 200, 200);
        Framed(root, s => (s.OutlineWidth, s.OutlineStyle, s.OutlineColor) = (6f, BorderStyle.Solid, Red));
        Assert.AreEqual((255, 0, 0), At(root, 47, 100));
    }

    [Test] public void AnOuterBoxStillCutsTheBorderOfAnInnerOne()
    {
        var root = Box(0, 0, 200, 200);
        var outer = Box(0, 0, 100, 200, s => s.OverflowX = s.OverflowY = Overflow.Hidden, root);
        Framed(outer);
        Assert.AreEqual((0, 0, 255), At(root, 90, 52));
        Assert.AreEqual((255, 255, 255), At(root, 110, 52));
        var order = PaintOrder.Of(root);
        Assert.AreSame(outer.Children[0], HitTester.HitTest(order, 90, 52));
        Assert.AreSame(root, HitTester.HitTest(order, 110, 52));
    }

    [Test] public void AnImageIsCutByTheRoundCornersOfItsOwnBox()
    {
        var root = Box(0, 0, 200, 200);
        var image = Box(50, 50, 100, 100, s =>
        {
            s.OverflowX = s.OverflowY = Overflow.Hidden;
            s.BorderRadius = new Corners<Length>(Length.FromPx(50f));
        }, root);
        image.ImageSource = "a.png";
        var images = new FixedImages();
        images.Sizes["a.png"] = (10f, 10f);
        var list = BuildList(root, Context(images: images));
        Assert.AreEqual(4, list.VertexCount);
        Assert.AreEqual((50f, 50f), (list.Vertices[0].CHX, list.Vertices[0].CRTL), "The shader gets the clip of the box.");
    }

    [Test] public void TheBorderIsHitAndHidesTheContentUnderIt()
    {
        var root = Box(0, 0, 200, 200);
        var framed = Framed(root);
        Fill(framed);
        var order = PaintOrder.Of(root);
        Assert.AreSame(framed, HitTester.HitTest(order, 52, 100));
        Assert.AreSame(framed.Children[0], HitTester.HitTest(order, 62, 100));
        Assert.AreSame(root, HitTester.HitTest(order, 45, 100));
    }
}
