using System.Collections.Immutable;
using System;
using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Baking;

/// <summary>Gradient baking: geometry, premultiplied interpolation, repeating periods and masks.</summary>
[TestFixture]
public sealed class GradientBakerTests
{
    /// <summary>Stop.</summary>
    private static GradientStop Stop(Color4 c, float? pct = null, float? px = null)
    {
        Length? pos = null;
        if (pct.HasValue) pos = Length.FromPercent(pct.Value);
        else if (px.HasValue) pos = Length.FromPx(px.Value);
        return new GradientStop(c, pos);
    }

    /// <summary>Linear.</summary>
    private static GradientImage Linear(float angle, bool repeating, params ImmutableArray<GradientStop> stops) =>
        new LinearGradient { AngleDeg = angle, Repeating = repeating, Stops = stops };

    /// <summary>Corner linear.</summary>
    private static GradientImage CornerLinear(GradientCorner corner, params ImmutableArray<GradientStop> stops) =>
        new LinearGradient { Corner = corner, Stops = stops };

    /// <summary>Conic.</summary>
    private static GradientImage Conic(float angle, bool repeating, params ImmutableArray<GradientStop> stops) =>
        new ConicGradient { AngleDeg = angle, Repeating = repeating, Stops = stops };

    /// <summary>Radial.</summary>
    private static GradientImage Radial(bool circle, params ImmutableArray<GradientStop> stops) =>
        new RadialGradient
        {
            Circle = circle,
            CenterX = Length.FromPercent(50), CenterY = Length.FromPercent(50), Stops = stops,
        };

    /// <summary>Bake.</summary>
    private static int Bake(BakedTextureCache c, GradientImage img, float w, float h, float scale = 1f) =>
        c.GetOrBake(new BakeRequest(img, null, w, h, scale, false));

    /// <summary>Bake masked.</summary>
    private static int BakeMasked(BakedTextureCache c, GradientImage img, GradientImage mask, float w, float h, float scale = 1f) =>
        c.GetOrBake(new BakeRequest(img, mask, w, h, scale, false));

    /// <summary>Reads one RGBA pixel from a baked texture.</summary>
    private static (byte r, byte g, byte b, byte a) Px(BakedTextureCache c, int id, int x, int y)
    {
        var t = c.Get(id);
        int o = (y * t.Width + x) * 4;
        return (t.Rgba[o], t.Rgba[o + 1], t.Rgba[o + 2], t.Rgba[o + 3]);
    }

    private static void ExpectNear((byte r, byte g, byte b, byte a) p, int r, int g, int b, int a, int tol = 2)
    {
        Assert.That(Math.Abs(p.r - r), Is.LessThanOrEqualTo(tol), $"R {p.r} vs {r}");
        Assert.That(Math.Abs(p.g - g), Is.LessThanOrEqualTo(tol), $"G {p.g} vs {g}");
        Assert.That(Math.Abs(p.b - b), Is.LessThanOrEqualTo(tol), $"B {p.b} vs {b}");
        Assert.That(Math.Abs(p.a - a), Is.LessThanOrEqualTo(tol), $"A {p.a} vs {a}");
    }

    /// <summary>Linear 0 deg runs bottom to top.</summary>
    [Test]
    public void Linear_0deg_RunsBottomToTop()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(0, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 10, 10);
        var t = c.Get(id);
        Assert.That(t.Width, Is.EqualTo(1)); // strip: vertical gradient
        Assert.That(t.Height, Is.EqualTo(10));
        ExpectNear(Px(c, id, 0, 9), 13, 13, 13, 255);
        ExpectNear(Px(c, id, 0, 0), 242, 242, 242, 255);
    }

    /// <summary>Linear 90 deg runs left to right.</summary>
    [Test]
    public void Linear_90deg_RunsLeftToRight()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 10, 10);
        ExpectNear(Px(c, id, 0, 0), 13, 13, 13, 255);
        ExpectNear(Px(c, id, 9, 0), 242, 242, 242, 255);
    }

    /// <summary>Linear 180 deg reverses.</summary>
    [Test]
    public void Linear_180deg_Reverses()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(180, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 10, 10);
        ExpectNear(Px(c, id, 0, 0), 13, 13, 13, 255);
        ExpectNear(Px(c, id, 0, 9), 242, 242, 242, 255);
    }

    /// <summary>Linear 45 deg corners.</summary>
    [Test]
    public void Linear_45deg_Corners()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(45, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 10, 10);
        ExpectNear(Px(c, id, 9, 0), 234, 234, 234, 255, 14);
        ExpectNear(Px(c, id, 0, 9), 21, 21, 21, 255, 14);
        var mid = Px(c, id, 4, 4);
        Assert.That(mid.r, Is.GreaterThan(90).And.LessThan(165));
    }

    /// <summary>Premultiplied to transparent no dark fringe.</summary>
    [Test]
    public void Premultiplied_ToTransparent_NoDarkFringe()
    {
        var c = new BakedTextureCache();
        var red = new Color4(1, 0, 0, 1);
        var clear = new Color4(0, 0, 1, 0);
        int id = Bake(c, Linear(90, false, Stop(red, 0), Stop(clear, 100)), 10, 10);
        var p = Px(c, id, 2, 0);
        Assert.That(p.r, Is.GreaterThan(240));
        Assert.That(p.g, Is.LessThan(10));
        Assert.That(p.b, Is.LessThan(10));
        Assert.That(p.a, Is.GreaterThan(150).And.LessThan(220));
    }

    /// <summary>Repeating45 period28 on40x40.</summary>
    [Test]
    public void Repeating45_Period28_On40x40()
    {
        var c = new BakedTextureCache();
        var gold = Color4.FromHex(0xFFD166);
        var ink = Color4.FromHex(0x0B0716);
        var img = Linear(45, true, Stop(gold, null, 0), Stop(gold, null, 14), Stop(ink, null, 14), Stop(ink, null, 28));
        int id = Bake(c, img, 40, 40);
        var row = new byte[40];
        for (int x = 0; x < 40; x++) row[x] = Px(c, id, x, 20).r;
        bool sawGold = false, sawInk = false;
        foreach (var v in row) { if (v > 200) sawGold = true; if (v < 40) sawInk = true; }
        Assert.That(sawGold, Is.True);
        Assert.That(sawInk, Is.True);
    }

    /// <summary>Repeating period exact on90deg.</summary>
    [Test]
    public void Repeating_PeriodExact_On90deg()
    {
        var c = new BakedTextureCache();
        var gold = Color4.FromHex(0xFFD166);
        var ink = Color4.FromHex(0x0B0716);
        var img = Linear(90, true, Stop(gold, null, 0), Stop(gold, null, 14), Stop(ink, null, 14), Stop(ink, null, 28));
        int id = Bake(c, img, 56, 10);
        for (int x = 0; x < 28; x++)
        {
            Assert.That(Px(c, id, x, 5), Is.EqualTo(Px(c, id, x + 28, 5)), $"x={x}");
        }
        Assert.That(Px(c, id, 0, 5).r, Is.GreaterThan(200));
        Assert.That(Px(c, id, 20, 5).r, Is.LessThan(40));
    }

    /// <summary>Checkerboard 12 x12 two opaque quadrants.</summary>
    [Test]
    public void Checkerboard_12x12_TwoOpaqueQuadrants()
    {
        var c = new BakedTextureCache();
        var white = Color4.White; var clear = Color4.Transparent;
        var img = Conic(0, true,
            Stop(white, 0), Stop(white, 25), Stop(clear, 25), Stop(clear, 50),
            Stop(white, 50), Stop(white, 75), Stop(clear, 75), Stop(clear, 100));
        int id = Bake(c, img, 12, 12);
        var tl = Px(c, id, 2, 2);
        var tr = Px(c, id, 9, 2);
        var br = Px(c, id, 9, 9);
        var bl = Px(c, id, 2, 9);
        Assert.That(tr.a, Is.GreaterThan(200), "top-right opaque");
        Assert.That(bl.a, Is.GreaterThan(200), "bottom-left opaque");
        Assert.That(tl.a, Is.LessThan(50), "top-left transparent");
        Assert.That(br.a, Is.LessThan(50), "bottom-right transparent");
    }

    /// <summary>Repeating mask alpha pattern.</summary>
    [Test]
    public void RepeatingMask_AlphaPattern()
    {
        var c = new BakedTextureCache();
        var fill = Linear(90, false, Stop(Color4.FromHex(0xFF0000), 0), Stop(Color4.FromHex(0xFF0000), 100));
        var mask = Linear(90, true,
            Stop(new Color4(0, 0, 0, 1), null, 0), Stop(new Color4(0, 0, 0, 1), null, 110),
            Stop(new Color4(0, 0, 0, 0), null, 110), Stop(new Color4(0, 0, 0, 0), null, 200));
        int id = BakeMasked(c, fill, mask, 600, 4);
        foreach (int x in new[] { 50, 250, 450 })
            Assert.That(Px(c, id, x, 2).a, Is.EqualTo(255), $"x={x} opaque");
        foreach (int x in new[] { 150, 350, 550 })
            Assert.That(Px(c, id, x, 2).a, Is.EqualTo(0), $"x={x} transparent");
        Assert.That(Px(c, id, 50, 2).r, Is.EqualTo(255));
    }

    /// <summary>A tiled gradient repeats only where it is told.</summary>
    [Test]
    public void ATiledGradientRepeatsOnlyWhereItIsTold()
    {
        var c = new BakedTextureCache();
        var image = Linear(90, false, Stop(new Color4(0, 0, 0, 0), 0), Stop(new Color4(0, 0, 0, 1), 100));
        int id = c.GetOrBake(new BakeRequest(image, null, 25, 25, 1f, false, new GradientTile(-5f, 4f, 10f, 10f, true, false)));
        int first = Px(c, id, 7, 5).a;
        Assert.That(first, Is.InRange(50, 80));
        Assert.That(Px(c, id, 17, 5).a, Is.EqualTo(first));
        Assert.That(Px(c, id, 7, 3).a, Is.Zero, "Above the only row of tiles.");
        Assert.That(Px(c, id, 9, 15).a, Is.Zero, "Below it.");
    }

    /// <summary>Mask multiplies alpha.</summary>
    [Test]
    public void Mask_MultipliesAlpha()
    {
        var c = new BakedTextureCache();
        var fill = Linear(90, false, Stop(Color4.White, 0), Stop(Color4.White, 100));
        var mask = Linear(90, false, Stop(new Color4(0, 0, 0, 0), 0), Stop(new Color4(0, 0, 0, 1), 100));
        int id = BakeMasked(c, fill, mask, 10, 10);
        Assert.That(Px(c, id, 0, 0).a, Is.LessThan(40));
        Assert.That(Px(c, id, 9, 0).a, Is.GreaterThan(215));
        Assert.That(Px(c, id, 5, 0).a, Is.InRange(110, 145));
    }

    /// <summary>Strip optimisation axis aligned linear.</summary>
    [Test]
    public void Strip_Optimisation_AxisAlignedLinear()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 20, 30);
        var t = c.Get(id);
        Assert.That(t.Width, Is.EqualTo(20));
        Assert.That(t.Height, Is.EqualTo(1));
        ExpectNear(Px(c, id, 0, 0), 6, 6, 6, 255);
        ExpectNear(Px(c, id, 19, 0), 249, 249, 249, 255);
    }

    /// <summary>Strip vertical is one pixel wide.</summary>
    [Test]
    public void Strip_Vertical_IsOnePixelWide()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(0, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 30, 20);
        var t = c.Get(id);
        Assert.That(t.Width, Is.EqualTo(1));
        Assert.That(t.Height, Is.EqualTo(20));
    }

    /// <summary>Radial circle centre lightest.</summary>
    [Test]
    public void Radial_Circle_CentreLightest()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Radial(true, Stop(Color4.White, 0), Stop(Color4.Black, 100)), 20, 20);
        Assert.That(Px(c, id, 10, 10).r, Is.GreaterThan(200));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(60));
    }

    /// <summary>Radial ellipse farthest corner.</summary>
    [Test]
    public void Radial_Ellipse_FarthestCorner()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Radial(false, Stop(Color4.White, 0), Stop(Color4.Black, 100)), 40, 10);
        Assert.That(Px(c, id, 20, 5).r, Is.GreaterThan(230));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(25));
        Assert.That(Px(c, id, 39, 5).r, Is.InRange(64, 94));
        Assert.That(Px(c, id, 20, 0).r, Is.InRange(78, 108));
    }

    /// <summary>Radial ellipse px stops along horizontal radius.</summary>
    [Test]
    public void Radial_Ellipse_PxStopsAlongHorizontalRadius()
    {
        var c = new BakedTextureCache();
        var img = Radial(false, Stop(Color4.White, null, 0), Stop(Color4.Black, null, 28.284f));
        int id = Bake(c, img, 40, 10);
        Assert.That(Px(c, id, 20, 5).r, Is.GreaterThan(230));
        Assert.That(Px(c, id, 39, 5).r, Is.InRange(64, 94));
    }

    /// <summary>Conic start angle.</summary>
    [Test]
    public void Conic_StartAngle()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Conic(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 20, 20);
        Assert.That(Px(c, id, 18, 10).r, Is.LessThan(80));
        Assert.That(Px(c, id, 1, 10).r, Is.GreaterThan(105).And.LessThan(145));
    }

    /// <summary>Magic corners square.</summary>
    [Test]
    public void MagicCorners_Square()
    {
        var c = new BakedTextureCache();
        void Check(GradientCorner corner, int namedX, int namedY, int oppX, int oppY, int o1X, int o1Y, int o2X, int o2Y, string label)
        {
            int id = Bake(c, CornerLinear(corner, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 21, 21);
            Assert.That(c.Get(id).Width, Is.EqualTo(21), label + " width");
            Assert.That(Px(c, id, namedX, namedY).r, Is.GreaterThan(235), label + " named corner");
            Assert.That(Px(c, id, oppX, oppY).r, Is.LessThan(20), label + " opposite corner");
            Assert.That(Px(c, id, o1X, o1Y).r, Is.InRange(118, 138), label + " neighbour 1");
            Assert.That(Px(c, id, o2X, o2Y).r, Is.InRange(118, 138), label + " neighbour 2");
        }
        Check(GradientCorner.TopLeft, 0, 0, 20, 20, 20, 0, 0, 20, "top-left");
        Check(GradientCorner.TopRight, 20, 0, 0, 20, 0, 0, 20, 20, "top-right");
        Check(GradientCorner.BottomRight, 20, 20, 0, 0, 20, 0, 0, 20, "bottom-right");
        Check(GradientCorner.BottomLeft, 0, 20, 20, 0, 0, 0, 20, 20, "bottom-left");
    }

    /// <summary>Magic corners wide.</summary>
    [Test]
    public void MagicCorners_Wide()
    {
        var c = new BakedTextureCache();
        void Check(GradientCorner corner, int namedX, int namedY, int oppX, int oppY, int o1X, int o1Y, int o2X, int o2Y, string label)
        {
            int id = Bake(c, CornerLinear(corner, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 200, 50);
            Assert.That(Px(c, id, namedX, namedY).r, Is.GreaterThan(240), label + " named");
            Assert.That(Px(c, id, oppX, oppY).r, Is.LessThan(15), label + " opposite");
            Assert.That(Px(c, id, o1X, o1Y).r, Is.InRange(118, 138), label + " neighbour1");
            Assert.That(Px(c, id, o2X, o2Y).r, Is.InRange(118, 138), label + " neighbour2");
        }
        Check(GradientCorner.TopLeft, 0, 0, 199, 49, 199, 0, 0, 49, "top-left");
        Check(GradientCorner.TopRight, 199, 0, 0, 49, 0, 0, 199, 49, "top-right");
        Check(GradientCorner.BottomRight, 199, 49, 0, 0, 199, 0, 0, 49, "bottom-right");
        Check(GradientCorner.BottomLeft, 0, 49, 199, 0, 0, 0, 199, 49, "bottom-left");
    }

    /// <summary>Center px scaled percent of device.</summary>
    [Test]
    public void CenterPx_ScaledPercentOfDevice()
    {
        var c = new BakedTextureCache();
        var img = new RadialGradient
        {
            Circle = true,
            CenterX = Length.FromPx(10), CenterY = Length.FromPercent(50),
            Stops = [Stop(Color4.White, 0), Stop(Color4.Black, 100)],
        };
        int id = Bake(c, img, 40, 50, 2f);
        Assert.That(Px(c, id, 20, 25).r, Is.GreaterThan(245));
        Assert.That(Px(c, id, 0, 25).r, Is.InRange(82, 110));
        int id1 = Bake(c, img, 40, 50, 1f);
        Assert.That(Px(c, id1, 10, 25).r, Is.GreaterThan(245));
    }

    /// <summary>Stop fixup clamp then spread.</summary>
    [Test]
    public void StopFixup_ClampThenSpread()
    {
        var red = new Color4(1, 0, 0, 1);
        var lime = new Color4(0, 1, 0, 1);
        var blue = new Color4(0, 0, 1, 1);
        var img = Linear(90, false,
            Stop(red, 80), Stop(lime), Stop(blue, 20), Stop(Color4.White), Stop(Color4.Black, 100));
        var c = new BakedTextureCache();
        int id = Bake(c, img, 100, 4);
        var p79 = Px(c, id, 79, 0);
        Assert.That(p79.r, Is.GreaterThan(240)); Assert.That(p79.g, Is.LessThan(15)); Assert.That(p79.b, Is.LessThan(15));
        var p84 = Px(c, id, 84, 0);
        Assert.That(p84.b, Is.GreaterThan(240)); Assert.That(p84.r, Is.InRange(100, 130));
        var p94 = Px(c, id, 94, 0);
        Assert.That(p94.r, Is.InRange(125, 155));
        Assert.That(Px(c, id, 99, 0).r, Is.LessThan(30));
    }

    /// <summary>Missing positions spread evenly.</summary>
    [Test]
    public void MissingPositions_SpreadEvenly()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black), Stop(Color4.White), Stop(Color4.Black)), 21, 10);
        Assert.That(Px(c, id, 10, 0).r, Is.GreaterThan(200));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(40));
        Assert.That(Px(c, id, 20, 0).r, Is.LessThan(40));
    }

    /// <summary>Positions never decrease.</summary>
    [Test]
    public void Positions_NeverDecrease()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black, 80), Stop(Color4.White, 20)), 10, 10);
        Assert.That(Px(c, id, 5, 0).r, Is.LessThan(20));
        Assert.That(Px(c, id, 9, 0).r, Is.GreaterThan(235));
    }

    /// <summary>Single stop solid.</summary>
    [Test]
    public void SingleStop_Solid()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(45, false, Stop(Color4.FromHex(0x336699), 0)), 8, 8);
        ExpectNear(Px(c, id, 4, 4), 0x33, 0x66, 0x99, 255);
    }

    /// <summary>Empty stops transparent.</summary>
    [Test]
    public void EmptyStops_Transparent()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false), 8, 8);
        Assert.That(Px(c, id, 4, 0).a, Is.EqualTo(0));
    }

    /// <summary>Device size not multiplied by scale.</summary>
    [Test]
    public void DeviceSize_NotMultipliedByScale()
    {
        var c = new BakedTextureCache();
        var img = Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100));
        int id = Bake(c, img, 40, 20, 2f);
        var t = c.Get(id);
        Assert.That(t.Width, Is.EqualTo(40));
        Assert.That(t.Height, Is.EqualTo(1));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(20));
        Assert.That(Px(c, id, 39, 0).r, Is.GreaterThan(235));
    }

    /// <summary>Px stops scaled by device scale.</summary>
    [Test]
    public void PxStops_ScaledByDeviceScale()
    {
        var c = new BakedTextureCache();
        var img = Linear(90, false, Stop(Color4.Black, null, 0), Stop(Color4.Black, null, 10), Stop(Color4.White, null, 10), Stop(Color4.White, null, 20));
        int id = Bake(c, img, 40, 10, 2f);
        Assert.That(c.Get(id).Width, Is.EqualTo(40));
        Assert.That(Px(c, id, 5, 0).r, Is.LessThan(25));
        Assert.That(Px(c, id, 35, 0).r, Is.GreaterThan(230));
        Assert.That(Px(c, id, 19, 0).r, Is.LessThan(10));
        Assert.That(Px(c, id, 20, 0).r, Is.GreaterThan(245));
    }

    /// <summary>Zero span repeating last colour.</summary>
    [Test]
    public void ZeroSpan_Repeating_LastColour()
    {
        var c = new BakedTextureCache();
        var img = Linear(90, true, Stop(Color4.Black, 0), Stop(Color4.White, 0));
        int id = Bake(c, img, 10, 10);
        ExpectNear(Px(c, id, 5, 0), 255, 255, 255, 255);
    }

    /// <summary>Texture size ceil and min one.</summary>
    [Test]
    public void TextureSize_CeilAndMinOne()
    {
        var c = new BakedTextureCache();
        var img = Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100));
        int id = Bake(c, img, 10.2f, 5.7f);
        Assert.That(c.Get(id).Width, Is.EqualTo(11));
        Assert.That(c.Get(id).Height, Is.EqualTo(1));
        int tiny = Bake(c, img, 0.1f, 0f);
        Assert.That(c.Get(tiny).Width, Is.EqualTo(1));
        Assert.That(c.Get(tiny).Height, Is.EqualTo(1));
    }

    /// <summary>Big texture whole gradient inside.</summary>
    [Test]
    public void BigTexture_WholeGradientInside()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 5000, 10);
        var t = c.Get(id);
        Assert.That(t.Width, Is.EqualTo(4096));
        Assert.That(t.Height, Is.EqualTo(1));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(10));
        Assert.That(Px(c, id, 4095, 0).r, Is.GreaterThan(245));
        Assert.That(Px(c, id, 2048, 0).r, Is.InRange(120, 136));
    }

    /// <summary>Fractional size samples spread.</summary>
    [Test]
    public void FractionalSize_SamplesSpread()
    {
        var c = new BakedTextureCache();
        int id = Bake(c, Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.White, 100)), 10.5f, 4);
        Assert.That(c.Get(id).Width, Is.EqualTo(11));
        Assert.That(Px(c, id, 10, 0).r, Is.InRange(238, 250));
        Assert.That(Px(c, id, 0, 0).r, Is.LessThan(20));
    }

    /// <summary>Hard edge anti aliased by supersampling.</summary>
    [Test]
    public void HardEdge_AntiAliasedBySupersampling()
    {
        var c = new BakedTextureCache();
        var img = Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.Black, 50), Stop(Color4.White, 50), Stop(Color4.White, 100));
        int id = Bake(c, img, 10, 10);
        Assert.That(Px(c, id, 4, 0).r, Is.LessThan(20));
        Assert.That(Px(c, id, 5, 0).r, Is.GreaterThan(235));
        var img2 = Linear(90, false, Stop(Color4.Black, 0), Stop(Color4.Black, 45), Stop(Color4.White, 45), Stop(Color4.White, 100));
        int id2 = Bake(c, img2, 10, 10);
        int mid = Px(c, id2, 4, 0).r;
        Assert.That(mid, Is.GreaterThan(60).And.LessThan(200), $"straddling pixel {mid} should be blended");
    }
}
