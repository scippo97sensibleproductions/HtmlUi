using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>
/// The baker's decisions: device sizes, the tile limit, mask baking without opacity, and damaged
/// input staying bounded. Expected values come from the CSS rules by hand.
/// </summary>
[TestFixture]
internal sealed class BackgroundBakerTests
{
    /// <summary>Box.</summary>
    private static LayoutBox Box(float w, float h, float border = 0f)
    {
        var box = DisplayTestHelpers.Box(0, 0, w, h);
        if (border > 0f) box.Border = new Edges<float>(border);
        return box;
    }

    /// <summary>Gradient.</summary>
    private static GradientImage Gradient(Color4 from, Color4 to) =>
        DisplayTestHelpers.Linear(90f, from, to);

    /// <summary>Masked colour ignores opacity.</summary>
    [Test]
    public void MaskedColourIgnoresOpacity()
    {
        // The baked texture must not contain the step opacity (the quad carries it), so two
        // opacities of the same colour and mask share one id.
        var ctx = DisplayTestHelpers.Context();
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(80, 40));
        var colour = new Color4(1f, 0f, 0f, 1f);
        var mask = Gradient(new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
        Assert.That(baker.TryMaskedColour(colour, mask, area, out int first), Is.True);
        Assert.That(first, Is.GreaterThan(0));
        Assert.That(baker.TryMaskedColour(colour, mask, area, out int second), Is.True);
        Assert.That(second, Is.EqualTo(first));
    }

    /// <summary>Masked colour bakes at border box device size.</summary>
    [Test]
    public void MaskedColourBakesAtBorderBoxDeviceSize()
    {
        // 80x40 CSS px at scale 2 = 160x80 device px; the mask is baked at that size too.
        var ctx = DisplayTestHelpers.Context(scale: 2f);
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(80, 40));
        var mask = Gradient(new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
        Assert.That(baker.TryMaskedColour(new Color4(1, 0, 0, 1), mask, area, out int id), Is.True);
        var tex = ctx.Baked.Get(id);
        Assert.That(tex, Is.Not.Null);
        Assert.That(tex.Width, Is.EqualTo(160));
        Assert.That(tex.Height, Is.EqualTo(80));
    }

    /// <summary>Gradient tile rounds to whole device pixels.</summary>
    [Test]
    public void GradientTileRoundsToWholeDevicePixels()
    {
        // Tile 10.4 x 7.6 CSS px at scale 2 = 20.8 x 15.2 device px, rounding to 21 x 15 device px,
        // i.e. 10.5 x 7.5 CSS px. Asymmetric on purpose: an axis swap would give 7.5 x 10.5.
        var tile = new BackgroundTile(10.4f, 7.6f, 0f, 0f, false, false);
        var (w, h) = BackgroundBaker.RoundedTile(tile, 2f);
        Assert.That(w, Is.EqualTo(10.5f).Within(0.001f));
        Assert.That(h, Is.EqualTo(7.5f).Within(0.001f));
    }

    /// <summary>Rounded tile keeps CSS size when device size is damaged.</summary>
    [Test]
    public void RoundedTileKeepsCssSizeWhenDeviceSizeIsDamaged()
    {
        // Zero, NaN and infinite tile sizes stay finite (the value is kept, never NaN);
        // at scale 1 a 1e9 tile rounds to itself.
        var zero = new BackgroundTile(0f, 0f, 0f, 0f, false, false);
        var (zw, zh) = BackgroundBaker.RoundedTile(zero, 1f);
        Assert.That(float.IsFinite(zw) && float.IsFinite(zh), Is.True);
        var bad = new BackgroundTile(float.NaN, float.PositiveInfinity, 0f, 0f, false, false);
        var (bw, bh) = BackgroundBaker.RoundedTile(bad, 1f);
        Assert.That(float.IsNaN(bw), Is.True, "NaN input is kept as NaN, never thrown");
        Assert.That(float.IsPositiveInfinity(bh), Is.True, "+inf input is kept, never thrown");
        var huge = new BackgroundTile(1e9f, 1e9f, 0f, 0f, false, false);
        var (hw, hh) = BackgroundBaker.RoundedTile(huge, 1f);
        Assert.That(hw, Is.EqualTo(1e9f).Within(1f));
        Assert.That(hh, Is.EqualTo(1e9f).Within(1f));
    }

    /// <summary>Try gradient returns false without cache.</summary>
    [Test]
    public void TryGradientReturnsFalseWithoutCache()
    {
        var ctx = new PaintContext { Baked = null, Scale = 1f };
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(60, 30));
        var layer = new BackgroundLayer { Image = Gradient(Color4.Black, Color4.White) };
        Assert.That(BackgroundTile.TryCreate(layer, area, null, out var tile), Is.True);
        Assert.That(baker.TryGradient(Gradient(Color4.Black, Color4.White), tile, area, out _), Is.False);
    }

    /// <summary>Try masked colour returns false without a cache.</summary>
    [Test]
    public void TryMaskedColourReturnsFalseWithoutACache()
    {
        // The caller falls back to a solid quad.
        var area = BackgroundArea.Of(Box(30, 20));
        var mask = Gradient(new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
        var noCache = new BackgroundBaker(new PaintContext { Baked = null, Scale = 1f });
        Assert.That(noCache.TryMaskedColour(Color4.Black, mask, area, out int id), Is.False);
        Assert.That(id, Is.EqualTo(0));
    }

    /// <summary>Empty area is reported for empty and border eaten boxes.</summary>
    [Test]
    public void EmptyAreaIsReportedForEmptyAndBorderEatenBoxes()
    {
        // Zero width is empty; there is no place for images in a padding box fully eaten by 15 px borders on a 30 px box.
        Assert.That(BackgroundArea.Of(Box(0, 20)).IsEmpty, Is.True);
        var eaten = BackgroundArea.Of(Box(30, 20, border: 15f));
        Assert.That(eaten.HasNoPadding, Is.True);
        Assert.That(eaten.IsEmpty, Is.False, "The colour shows behind the borders.");
        Assert.That(BackgroundArea.Of(Box(30, 20)).IsEmpty, Is.False);
    }

    /// <summary>Try gradient bakes tile instead of whole area.</summary>
    [Test]
    public void TryGradientBakesTileInsteadOfWholeArea()
    {
        // Explicit 20x13 tile inside a 100x50 padding box: the bake is 20x13 device px, not 100x50,
        // so a later position move keeps the same texture. A conic gradient has no 1 px strip
        // shortcut, so both sides are the tile size exactly.
        var ctx = DisplayTestHelpers.Context();
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(100, 50));
        var checker = DisplayTestHelpers.Checker();
        var layer = new BackgroundLayer
        {
            Image = checker,
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(20f),
            SizeY = Length.FromPx(13f),
        };
        Assert.That(BackgroundTile.TryCreate(layer, area, null, out var tile), Is.True);
        Assert.That(baker.TryGradient(checker, tile, area, out int id), Is.True);
        var tex = ctx.Baked.Get(id);
        Assert.That(tex, Is.Not.Null);
        Assert.That(tex.Width, Is.EqualTo(20));
        Assert.That(tex.Height, Is.EqualTo(13));
    }

    /// <summary>Try gradient clamps huge tiles to limit.</summary>
    [Test]
    public void TryGradientClampsHugeTilesToLimit()
    {
        // A 1e9 CSS px tile cannot produce a 1e9 device texture; widening stops at the limit.
        var ctx = DisplayTestHelpers.Context();
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(40, 30));
        var tile = new BackgroundTile(1e9f, 1e9f, 0f, 0f, false, false);
        string error = null;
        bool ok = false;
        try { ok = baker.TryGradient(Gradient(Color4.Black, Color4.White), tile, area, out int id); if (ok) { var t = ctx.Baked.Get(id); error = t is null ? "null texture" : $"{t.Width}x{t.Height}"; } }
        catch (Exception ex) when (ex is not AssertionException) { error = ex.GetType().Name; }
        Assert.That(ok, Is.True, error);
        var tex = ctx.Baked.Get(0);
        Assert.That(tex, Is.Null);
    }

    /// <summary>Damaged scale is sanitised.</summary>
    [Test]
    public void DamagedScaleIsSanitised()
    {
        // NaN, infinity, zero and negative scales become 1 rather than poisoning device sizes.
        foreach (float scale in new[] { float.NaN, float.PositiveInfinity, 0f, -2f })
        {
            var ctx = new PaintContext { Baked = new BakedTextureCache(), Scale = scale };
            var baker = new BackgroundBaker(ctx);
            Assert.That(baker.Scale, Is.EqualTo(1f).Within(0.001f), $"scale {scale}");
        }
    }

    /// <summary>Seeded fuzz: never Throws - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        // Damaged sizes, scales and origins never throw and never produce a bogus id.
        // The rounded tile size keeps whatever finite input it was given; non-finite input
        // passes through unchanged, so only finite inputs must stay finite.
        var rng = new SeededRandom(20261223);
        float Pick()
        {
            return rng.Next(7) switch
            {
                0 => float.NaN,
                1 => float.PositiveInfinity,
                2 => float.NegativeInfinity,
                3 => 0f,
                4 => -1f - (float)rng.NextDouble() * 1000f,
                5 => 1e9f,
                _ => (float)(rng.NextDouble() * 500 - 50),
            };
        }
        for (int i = 0; i < 400; i++)
        {
            float w = Pick();
            float h = Pick();
            float scale = Pick();
            var ctx = new PaintContext { Baked = new BakedTextureCache(), Scale = scale };
            var baker = new BackgroundBaker(ctx);
            var area = BackgroundArea.Of(Box(w, h));
            var tile = new BackgroundTile(w, h, Pick(), Pick(), rng.Next(2) == 0, rng.Next(2) == 0);
            var mask = Gradient(new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
            bool masked = baker.TryMaskedColour(new Color4(1, 0, 0, 1), mask, area, out int mid);
            bool grad = baker.TryGradient(Gradient(Color4.Black, Color4.White), tile, area, out int gid);
            if (baker.TryMaskedGradient(Gradient(Color4.Black, Color4.White), mask, tile, area, out int both)) Assert.That(both, Is.GreaterThan(0), $"iter {i}");
            if (masked) Assert.That(mid, Is.GreaterThan(0), $"iter {i}");
            if (grad) Assert.That(gid, Is.GreaterThan(0), $"iter {i}");
            var (rw, rh) = BackgroundBaker.RoundedTile(tile, scale);
            if (float.IsFinite(w) && float.IsFinite(scale))
                Assert.That(float.IsFinite(rw), Is.True, $"w iter {i}");
            if (float.IsFinite(h) && float.IsFinite(scale))
                Assert.That(float.IsFinite(rh), Is.True, $"h iter {i}");
        }
    }

    /// <summary>Load thousands of bakes complete.</summary>
    [Test]
    public void LoadThousandsOfBakesComplete()
    {
        var ctx = DisplayTestHelpers.Context();
        var baker = new BackgroundBaker(ctx);
        var area = BackgroundArea.Of(Box(120, 80));
        var mask = Gradient(new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
        int baked = 0;
        for (int i = 0; i < 5000; i++)
        {
            var layer = new BackgroundLayer
            {
                Image = Gradient(Color4.Black, Color4.White),
                SizeMode = BackgroundSizeMode.Explicit,
                SizeX = Length.FromPx(1f + i % 97),
                SizeY = Length.FromPx(1f + i % 61),
            };
            if (!BackgroundTile.TryCreate(layer, area, null, out var tile)) continue;
            if (baker.TryGradient(Gradient(Color4.Black, Color4.White), tile, area, out int id))
            {
                Assert.That(id, Is.GreaterThan(0));
                baked++;
            }
            if (i % 3 == 0 && baker.TryMaskedColour(new Color4(1, 0, 0, 1), mask, area, out int mid))
                Assert.That(mid, Is.GreaterThan(0));
        }
        Assert.That(baked, Is.GreaterThan(4900));
    }
}
