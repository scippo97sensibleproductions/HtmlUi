using System;
using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Basic box painting: backgrounds, borders, shadows, opacity and visibility.</summary>
[TestFixture]
internal sealed class PaintBasicTests
{
    /// <summary>Solid background fills border box.</summary>
    [Test]
    public void SolidBackgroundFillsBorderBox()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 30, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 50);
        var p = DisplayTestHelpers.Px(img, 20, 15);
        Assert.That(p.R, Is.GreaterThan(240));
        Assert.That(p.G, Is.LessThan(15));
        Assert.That(DisplayTestHelpers.Px(img, 50, 40).R, Is.EqualTo(255)); // white backdrop
    }

    /// <summary>Transparent background paints nothing.</summary>
    [Test]
    public void TransparentBackgroundPaintsNothing()
    {
        var root = DisplayTestHelpers.Box(0, 0, 20, 20);
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        Assert.That(list.VertexCount, Is.EqualTo(0));
    }

    /// <summary>Border ring paints and centre stays empty.</summary>
    [Test]
    public void BorderRingPaintsAndCentreStaysEmpty()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BorderWidth = new Edges<float>(6f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
            s.BorderColor = new Edges<Color4>(new Color4(0, 0, 1, 1));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var edge = DisplayTestHelpers.Px(img, 20, 3);
        Assert.That(edge.B, Is.GreaterThan(240));
        Assert.That(edge.R, Is.LessThan(15));
        var centre = DisplayTestHelpers.Px(img, 20, 20);
        Assert.That(centre.R, Is.EqualTo(255), "centre shows white backdrop");
    }

    /// <summary>Border style none side paints nothing on that side.</summary>
    [Test]
    public void BorderStyleNoneSidePaintsNothingOnThatSide()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BorderWidth = new Edges<float>(6f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.None, BorderStyle.Solid, BorderStyle.None, BorderStyle.None);
            s.BorderColor = new Edges<Color4>(new Color4(0, 1, 0, 1));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        Assert.That(DisplayTestHelpers.Px(img, 20, 3).G, Is.EqualTo(255)); // no top border: white
        Assert.That(DisplayTestHelpers.Px(img, 37, 20).G, Is.GreaterThan(240), "right border green");
        Assert.That(DisplayTestHelpers.Px(img, 37, 20).R, Is.LessThan(15));
    }

    /// <summary>Different border colours use mitred sides.</summary>
    [Test]
    public void DifferentBorderColoursUseMitredSides()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BorderWidth = new Edges<float>(8f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
            s.BorderColor = new Edges<Color4>(
                new Color4(1, 0, 0, 1), new Color4(0, 1, 0, 1), new Color4(0, 0, 1, 1), new Color4(1, 1, 0, 1));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var top = DisplayTestHelpers.Px(img, 20, 4);
        Assert.That(top.R, Is.GreaterThan(240));
        var right = DisplayTestHelpers.Px(img, 36, 20);
        Assert.That(right.G, Is.GreaterThan(240));
        var bottom = DisplayTestHelpers.Px(img, 20, 36);
        Assert.That(bottom.B, Is.GreaterThan(240));
        var left = DisplayTestHelpers.Px(img, 4, 20);
        Assert.That(left.R, Is.GreaterThan(240));
        Assert.That(left.G, Is.GreaterThan(200));
    }

    /// <summary>Outer shadow offset side is dark under box is cut out.</summary>
    [Test]
    public void OuterShadowOffsetSideIsDarkUnderBoxIsCutOut()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = Color4.White;
            s.BoxShadows = [new Shadow { OffsetX = 10, OffsetY = 0, Blur = 0, Color = Color4.Black }];
        });
        // Place the box at (10,10) so the shadow band is visible in frame.
        root.X = 10; root.Y = 10;
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 90, 70);
        var band = DisplayTestHelpers.Px(img, 10 + 40 + 5, 30);
        Assert.That(band.R, Is.LessThan(40), "shadow band right of box");
        var under = DisplayTestHelpers.Px(img, 30, 30);
        Assert.That(under.R, Is.EqualTo(255), "white box on top");
    }

    /// <summary>Outer shadow spread grows.</summary>
    [Test]
    public void OuterShadowSpreadGrows()
    {
        var baseBox = DisplayTestHelpers.Box(20, 20, 40, 40, s =>
        {
            s.BoxShadows = [new Shadow { Blur = 0, Spread = 0, Color = Color4.Black }];
        });
        var spreadBox = DisplayTestHelpers.Box(20, 20, 40, 40, s =>
        {
            s.BoxShadows = [new Shadow { Blur = 0, Spread = 8, Color = Color4.Black }];
        });
        var a = DisplayTestHelpers.RenderBox(baseBox, DisplayTestHelpers.Context(), 100, 100);
        var b = DisplayTestHelpers.RenderBox(spreadBox, DisplayTestHelpers.Context(), 100, 100);
        // 4px above the box: only the spread shadow reaches.
        Assert.That(DisplayTestHelpers.Px(a, 40, 16).R, Is.EqualTo(255));
        Assert.That(DisplayTestHelpers.Px(b, 40, 16).R, Is.LessThan(40));
    }

    /// <summary>Inset shadow darkens inside edge only.</summary>
    [Test]
    public void InsetShadowDarkensInsideEdgeOnly()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = Color4.White;
            s.BoxShadows = [new Shadow { Inset = true, OffsetX = 0, OffsetY = 0, Blur = 0, Spread = 10, Color = Color4.Black }];
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var edge = DisplayTestHelpers.Px(img, 1, 20);
        Assert.That(edge.R, Is.LessThan(60), "left edge darkened");
        var centre = DisplayTestHelpers.Px(img, 20, 20);
        Assert.That(centre.R, Is.GreaterThan(200), "centre untouched");
    }

    /// <summary>Visibility hidden suppresses self but not child.</summary>
    [Test]
    public void VisibilityHiddenSuppressesSelfButNotChild()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.Visibility = Visibility.Hidden;
            s.BackgroundColor = new Color4(1, 0, 0, 1);
        });
        DisplayTestHelpers.Box(10, 10, 10, 10, s => s.BackgroundColor = new Color4(0, 0, 1, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        Assert.That(DisplayTestHelpers.Px(img, 5, 5).R, Is.EqualTo(255), "parent red hidden");
        Assert.That(DisplayTestHelpers.Px(img, 15, 15).B, Is.GreaterThan(240), "child still paints");
    }

    /// <summary>Opacity zero subtree skipped.</summary>
    [Test]
    public void OpacityZeroSubtreeSkipped()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        DisplayTestHelpers.Box(5, 5, 10, 10, s =>
        {
            s.Opacity = 0f;
            s.BackgroundColor = new Color4(0, 0, 1, 1);
        }, root);
        var list = DisplayTestHelpers.BuildList(root, DisplayTestHelpers.Context());
        var img = DisplayTestHelpers.Render(list, 50, 50);
        Assert.That(DisplayTestHelpers.Px(img, 10, 10).B, Is.LessThan(15));
    }

    /// <summary>Opacity multiplies into descendants.</summary>
    [Test]
    public void OpacityMultipliesIntoDescendants()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s => s.Opacity = 0.5f);
        DisplayTestHelpers.Box(0, 0, 40, 40, s => s.BackgroundColor = new Color4(1, 0, 0, 1), root);
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var p = DisplayTestHelpers.Px(img, 20, 20);
        // 50% red over white: R=255, G=B~128.
        Assert.That(p.R, Is.GreaterThan(240));
        Assert.That(p.G, Is.InRange(100, 155));
    }

    /// <summary>Rounded corner cuts paint.</summary>
    [Test]
    public void RoundedCornerCutsPaint()
    {
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.BorderRadius = new Corners<Length>(Length.FromPx(20f));
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 50, 50);
        var corner = DisplayTestHelpers.Px(img, 1, 1);
        Assert.That(corner.R, Is.EqualTo(255), "corner clipped shows white");
        Assert.That(DisplayTestHelpers.Px(img, 20, 20).R, Is.GreaterThan(240));
    }

    /// <summary>Outline paints outside border.</summary>
    [Test]
    public void OutlinePaintsOutsideBorder()
    {
        var root = DisplayTestHelpers.Box(10, 10, 40, 40, s =>
        {
            s.OutlineWidth = 3;
            s.OutlineOffset = 2;
            s.OutlineColor = new Color4(0, 0, 1, 1);
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 80, 80);
        // Outline band sits 2px outside the border box: sample 1px outside at x=9.
        var p = DisplayTestHelpers.Px(img, 9, 30);
        Assert.That(p.B, Is.GreaterThan(150));
    }

    /// <summary>Scale multiplies device geometry.</summary>
    [Test]
    public void ScaleMultipliesDeviceGeometry()
    {
        var root = DisplayTestHelpers.Box(0, 0, 20, 10, s => s.BackgroundColor = new Color4(1, 0, 0, 1));
        var ctx2 = DisplayTestHelpers.Context(scale: 2f);
        var img = DisplayTestHelpers.RenderBox(root, ctx2, 60, 30);
        Assert.That(DisplayTestHelpers.Px(img, 39, 19).R, Is.GreaterThan(240), "inside at 2x");
        Assert.That(DisplayTestHelpers.Px(img, 41, 19).R, Is.EqualTo(255), "outside at 2x");
    }

    /// <summary>A spread shadow leaves no gap at round corners.</summary>
    [Test]
    public void ASpreadShadowLeavesNoGapAtRoundCorners()
    {
        var root = DisplayTestHelpers.Box(20, 20, 60, 60, s =>
        {
            s.BorderRadius = new Corners<Length>(Length.FromPx(10));
            s.BackgroundColor = Color4.Black;
            s.BoxShadows = [new Shadow { Spread = 20, Color = Color4.Black }];
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 100, 100);
        // Along the diagonal of the top left corner, from inside the shadow to inside the box.
        for (int i = 12; i < 40; i++) Assert.That(DisplayTestHelpers.Px(img, i, i).R, Is.LessThan(90), $"gap at {i}");
    }

    /// <summary>A shadow does not show through a transparent round box.</summary>
    [Test]
    public void AShadowDoesNotShowThroughATransparentRoundBox()
    {
        var root = DisplayTestHelpers.Box(20, 20, 60, 60, s =>
        {
            s.BorderRadius = new Corners<Length>(Length.FromPx(10));
            s.BoxShadows = [new Shadow { Spread = 20, Color = Color4.Black }];
        });
        var img = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 100, 100);
        Assert.That(DisplayTestHelpers.Px(img, 25, 25).R, Is.GreaterThan(200), "inside the corner of the box");
        Assert.That(DisplayTestHelpers.Px(img, 21, 21).R, Is.LessThan(60), "outside the corner of the box");
    }

    /// <summary>The spread of an inset shadow tightens its corners.</summary>
    [Test]
    public void TheSpreadOfAnInsetShadowTightensItsCorners()
    {
        var root = DisplayTestHelpers.Box(0, 0, 60, 60, s =>
        {
            s.BorderRadius = new Corners<Length>(Length.FromPx(20f));
            s.BoxShadows = [new Shadow { Inset = true, Spread = 10f, Color = Color4.Black }];
        });
        var image = DisplayTestHelpers.RenderBox(root, DisplayTestHelpers.Context(), 60, 60);
        Assert.That(DisplayTestHelpers.Px(image, 14, 14).R, Is.GreaterThan(200), "Inside the hole, whose corner has a radius of 20 - 10.");
        Assert.That(DisplayTestHelpers.Px(image, 11, 11).R, Is.LessThan(60), "Outside its corner.");
    }
}
