using System;
using System.Diagnostics;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Text.Raster;

/// <summary>Shelf packing, caching, version monotonicity and refusal behaviour of the glyph atlas.</summary>
[TestFixture]
internal class GlyphAtlasTests
{
    /// <summary>Load face.</summary>
    private static FontFace LoadFace(string file = "RobotoCondensed-Regular.ttf") =>
        FontFace.Load(Fonts.FontBytes.Roboto(file), file);

    /// <summary>Overlap.</summary>
    private static bool Overlap(AtlasGlyph a, AtlasGlyph b)
    {
        if (a.Page != b.Page) return false;
        return a.X < b.X + b.Width && b.X < a.X + a.Width
            && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
    }

    /// <summary>Overlap.</summary>
    private static bool Overlap(PackedRect a, PackedRect b)
    {
        if (a.Page != b.Page) return false;
        return a.X < b.X + b.Width && b.X < a.X + a.Width
            && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
    }

    /// <summary>Packer never overlaps for random sizes.</summary>
    [Test]
    public void PackerNeverOverlapsForRandomSizes()
    {
        var rand = new SeededRandom(12345);
        var packer = new ShelfPacker(2048, 4);
        var rects = new PackedRect[500];
        for (int i = 0; i < 500; i++)
        {
            int w = 2 + (int)(rand.NextDouble() * 200);
            int h = 2 + (int)(rand.NextDouble() * 200);
            Assert.IsTrue(packer.TryPack(w, h, out rects[i]), $"rect {i} {w}x{h} should pack");
        }
        for (int i = 0; i < 500; i++)
        for (int j = i + 1; j < 500; j++)
            Assert.IsFalse(Overlap(rects[i], rects[j]), $"rects {i} and {j} overlap");
        foreach (PackedRect r in rects)
        {
            Assert.GreaterOrEqual(r.X, 1);
            Assert.GreaterOrEqual(r.Y, 1);
            Assert.LessOrEqual(r.X + r.Width, 2048 - 1);
            Assert.LessOrEqual(r.Y + r.Height, 2048 - 1);
        }
    }

    /// <summary>Packer refuses oversized and respects page limit.</summary>
    [Test]
    public void PackerRefusesOversizedAndRespectsPageLimit()
    {
        var packer = new ShelfPacker(100, 2);
        Assert.IsFalse(packer.TryPack(99, 10, out _));
        Assert.IsFalse(packer.TryPack(10, 99, out _));
        Assert.AreEqual(0, packer.PageCount);
        Assert.IsTrue(packer.TryPack(90, 90, out PackedRect first));
        Assert.AreEqual(0, first.Page);
        // Second 90x90 needs a new page (93px shelf height used on page 0). Third exceeds 2 pages.
        Assert.IsTrue(packer.TryPack(90, 90, out PackedRect second));
        Assert.AreEqual(1, second.Page);
        Assert.IsFalse(packer.TryPack(90, 90, out _));
        packer.Reset();
        Assert.AreEqual(0, packer.PageCount);
        Assert.IsTrue(packer.TryPack(90, 90, out _));
    }

    /// <summary>Atlas caches and hits without allocation.</summary>
    [Test]
    public void AtlasCachesAndHitsWithoutAllocation()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int glyph = face.GlyphIndex('A');
        Assert.IsTrue(atlas.TryGet(face, glyph, 20f, 0, out AtlasGlyph first));
        Assert.IsTrue(atlas.TryGet(face, glyph, 20f, 0, out AtlasGlyph second));
        Assert.AreEqual(first, second);

        Assert.IsTrue(atlas.TryGet(face, glyph, 20f, 0, out _)); // warm JIT
        long before = GC.GetAllocatedBytesForCurrentThread();
        Assert.IsTrue(atlas.TryGet(face, glyph, 20f, 0, out _));
        long used = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Less(used, 512, $"hit allocated {used} bytes");
    }

    /// <summary>Quarter rounded size keys share entry.</summary>
    [Test]
    public void QuarterRoundedSizeKeysShareEntry()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int glyph = face.GlyphIndex('B');
        Assert.IsTrue(atlas.TryGet(face, glyph, 20.1f, 0, out AtlasGlyph a));
        Assert.IsTrue(atlas.TryGet(face, glyph, 20.12f, 0, out AtlasGlyph b));
        Assert.AreEqual(a, b); // both round to 20.0
        Assert.IsTrue(atlas.TryGet(face, glyph, 20.2f, 0, out AtlasGlyph c));
        Assert.AreNotEqual(a, c);
    }

    /// <summary>Page version never goes back across reset.</summary>
    [Test]
    public void PageVersionNeverGoesBackAcrossReset()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int g1 = face.GlyphIndex('A');
        int g2 = face.GlyphIndex('B');
        Assert.IsTrue(atlas.TryGet(face, g1, 20f, 0, out _));
        int v1 = atlas.Pages[0].Version;
        Assert.IsTrue(atlas.TryGet(face, g2, 20f, 0, out _));
        int v2 = atlas.Pages[0].Version;
        Assert.Greater(v2, v1);

        atlas.Reset();
        Assert.IsTrue(atlas.TryGet(face, g1, 20f, 0, out _));
        Assert.Greater(atlas.Pages[0].Version, v2, "version after Reset must exceed the pre-Reset version");
    }

    /// <summary>Reset drops pages and bumps generation.</summary>
    [Test]
    public void ResetDropsPagesAndBumpsGeneration()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        Assert.IsTrue(atlas.TryGet(face, face.GlyphIndex('A'), 20f, 0, out _));
        int gen = atlas.Generation;
        atlas.Reset();
        Assert.AreEqual(gen + 1, atlas.Generation);
        Assert.AreEqual(0, atlas.Pages.Count);
    }

    /// <summary>Empty glyph creates no page.</summary>
    [Test]
    public void EmptyGlyphCreatesNoPage()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int space = face.GlyphIndex(' ');
        Assert.IsTrue(atlas.TryGet(face, space, 20f, 0, out AtlasGlyph g));
        Assert.AreEqual(0, g.Width);
        Assert.AreEqual(0, g.Height);
        Assert.AreEqual(0, atlas.Pages.Count);
    }

    /// <summary>Oversized glyph refused and remembered.</summary>
    [Test]
    public void OversizedGlyphRefusedAndRemembered()
    {
        // Roboto 'W' at a huge size exceeds one page; refusal is cached until Reset.
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int glyph = face.GlyphIndex('W');
        Assert.IsFalse(atlas.TryGet(face, glyph, 5000f, 0, out _));
        Assert.AreEqual(0, atlas.Pages.Count);
        Assert.IsFalse(atlas.TryGet(face, glyph, 5000f, 0, out _));
        atlas.Reset();
        Assert.IsFalse(atlas.TryGet(face, glyph, 5000f, 0, out _)); // still too large, rechecked after Reset
        Assert.IsTrue(atlas.TryGet(face, glyph, 20f, 0, out _)); // normal size still works
    }

    /// <summary>More than four pages resets and continues.</summary>
    [Test]
    public void MoreThanFourPagesResetsAndContinues()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        int genBefore = atlas.Generation;
        // Many distinct large glyphs exhaust four pages and force one Reset.
        for (int cp = 33; cp < 33 + 20000 && atlas.Generation == genBefore; cp++)
        {
            int g = face.GlyphIndex(cp);
            if (g == 0) continue;
            Assert.IsTrue(atlas.TryGet(face, g, 300f, 0, out _), $"cp {cp} should place");
        }
        Assert.Greater(atlas.Generation, genBefore);
        Assert.LessOrEqual(atlas.Pages.Count, 4);
    }

    /// <summary>Null face rejected.</summary>
    [Test]
    public void NullFaceRejected()
    {
        var atlas = new GlyphAtlas();
        Assert.IsFalse(atlas.TryGet(null, 1, 20f, 0, out _));
        Assert.AreEqual(0, atlas.Pages.Count);
    }

    /// <summary>Rasterising200 glyphs is fast.</summary>
    [Test]
    public void Rasterising200GlyphsIsFast()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        // Warm-up.
        for (int i = 0; i < 20; i++) Assert.IsTrue(atlas.TryGet(face, face.GlyphIndex(65 + i), 48f, 0, out _));
        var sw = Stopwatch.StartNew();
        int placed = 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        for (int cp = 33; cp < 33 + 2000 && placed < 200; cp++)
        {
            int g = face.GlyphIndex(cp);
            if (g == 0 || !seen.Add(g)) continue;
            if (atlas.TryGet(face, g, 48f, 0, out _)) placed++;
        }
        sw.Stop();
        Assert.AreEqual(200, placed);
        Assert.Less(sw.ElapsedMilliseconds, 250, $"200 glyphs took {sw.ElapsedMilliseconds}ms");
    }

    /// <summary>Atlas packs many glyphs without overlap.</summary>
    [Test]
    public void AtlasPacksManyGlyphsWithoutOverlap()
    {
        FontFace face = LoadFace();
        var atlas = new GlyphAtlas();
        AtlasGlyph[] placedGlyphs = new AtlasGlyph[200];
        int n = 0;
        for (int cp = 33; n < 200; cp++)
        {
            int g = face.GlyphIndex(cp);
            if (g == 0) continue;
            Assert.IsTrue(atlas.TryGet(face, g, 48f, 0, out placedGlyphs[n]));
            n++;
        }
        for (int i = 0; i < n; i++)
        for (int j = i + 1; j < n; j++)
            Assert.IsFalse(Overlap(placedGlyphs[i], placedGlyphs[j]), $"glyphs {i} and {j} overlap");
    }

    /// <summary>A full atlas can refuse instead of dropping glyphs in use.</summary>
    [Test]
    public void AFullAtlasCanRefuseInsteadOfDroppingGlyphsInUse()
    {
        var atlas = new GlyphAtlas { KeepsWhenFull = true };
        FontFace face = LoadFace();
        int refused = 0;
        for (int glyph = 1; glyph < 200 && refused == 0; glyph++)
            if (!atlas.TryGet(face, glyph, 900f, 0, out _)) refused++;
        Assert.AreEqual(1, refused);
        Assert.AreEqual(0, atlas.Generation);
    }
}
