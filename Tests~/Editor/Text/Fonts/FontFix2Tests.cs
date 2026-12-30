using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Damaged-entry degradation and composite explosion tests for the structure pass.</summary>
[TestFixture]
internal class FontFix2Tests
{
    private static readonly int[] ExpectedDamagedSimpleGlyphDegradesToEmptyAndCaches = new[] { 9 };
    private static readonly int[] ExpectedHugeSimpleGlyphDegradesToEmpty = new[] { 69999 };
    /// <summary>Load.</summary>
    private static FontFace Load(byte[] font) => FontFace.Load(font, "synthetic.ttf");
    /// <summary>Put16.</summary>
    private static void Put16(byte[] b, int pos, int v) => FontBytes.PutU16(b, pos, v);
    /// <summary>Put s16.</summary>
    private static void PutS16(byte[] b, int pos, int v) => FontBytes.PutI16(b, pos, v);
    /// <summary>Get16.</summary>
    private static ushort Get16(byte[] b, int pos) => FontBytes.U16(b, pos);

    /// <summary>Reads bytes from a buffer.</summary>
    private static byte[] Read(byte[] b, int start, int len)
    {
        var r = new byte[len];
        Array.Copy(b, start, r, 0, len);
        return r;
    }

    /// <summary>Replace glyph.</summary>
    private static byte[] ReplaceGlyph(byte[] font, int glyphId, byte[] glyphBytes)
    {
        var tables = FontBytes.ReadTables(font);
        byte[] locaBytes = tables["loca"];
        byte[] glyfBytes = tables["glyf"];
        int start = Get16(locaBytes, glyphId * 2) * 2;
        int end = Get16(locaBytes, (glyphId + 1) * 2) * 2;
        var grown = new List<byte>();
        grown.AddRange(Read(glyfBytes, 0, start));
        grown.AddRange(glyphBytes);
        if (glyphBytes.Length % 2 == 1)
            grown.Add((byte)0);
        grown.AddRange(Read(glyfBytes, end, glyfBytes.Length - end));
        if (grown.Count > 0x1FFFE)
            throw new InvalidOperationException("glyf too large for short loca in test");
        int[] loca = new int[locaBytes.Length / 2];
        for (int i = 0; i < loca.Length; i++)
            loca[i] = Get16(locaBytes, i * 2) * 2;
        int delta = grown.Count - glyfBytes.Length;
        for (int i = glyphId + 1; i < loca.Length; i++)
            loca[i] += delta;
        var newLoca = new byte[loca.Length * 2];
        for (int i = 0; i < loca.Length; i++)
            Put16(newLoca, i * 2, loca[i] / 2);
        byte[] result = FontBytes.WithTable(font, "glyf", grown.ToArray());
        return FontBytes.WithTable(result, "loca", newLoca);
    }

    /// <summary>Simple header glyph.</summary>
    private static byte[] SimpleHeaderGlyph(int contourCount, int[] endPts, byte[] flagsAndRest)
    {
        var bytes = new List<byte>();
        void U16(int v) { bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); }
        U16(contourCount);
        for (int i = 0; i < 4; i++) U16(0);
        foreach (int e in endPts) U16(e);
        U16(0);
        bytes.AddRange(flagsAndRest);
        return bytes.ToArray();
    }

    /// <summary>Composite.</summary>
    private static byte[] Composite(int component, int flags, byte[] args, byte[] scales)
    {
        var bytes = new List<byte>();
        void U16(int v) { bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); }
        U16(unchecked((int)0xFFFF));
        for (int i = 0; i < 4; i++) U16(0);
        U16(flags);
        U16(component);
        bytes.AddRange(args);
        bytes.AddRange(scales);
        return bytes.ToArray();
    }

    // Truncated flag stream: declares 10 points but the glyph body ends immediately.
    [Test]
    public void DamagedSimpleGlyphDegradesToEmptyAndCaches()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int iGlyph = probe.GlyphIndex('I');
        byte[] bad = SimpleHeaderGlyph(1, ExpectedDamagedSimpleGlyphDegradesToEmptyAndCaches, Array.Empty<byte>());
        byte[] final = ReplaceGlyph(font, iGlyph, bad);
        FontFace face = Load(final);
        Assert.That(face.Outline(iGlyph).Contours.Count, Is.EqualTo(0));
        Assert.AreSame(face.Outline(iGlyph), face.Outline(iGlyph));
        // Healthy glyphs in the same face still read.
        Assert.That(face.Outline(face.GlyphIndex('O')).Contours.Count, Is.EqualTo(2));
    }

    /// <summary>Damaged cmap entry degrades to zero.</summary>
    [Test]
    public void DamagedCmapEntryDegradesToZero()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        var tables = FontBytes.ReadTables(font);
        byte[] cmap = (byte[])tables["cmap"].Clone();
        // Corrupt the 3/1 format-4 glyphIdArray pointer region by shrinking segCountX2 in the chosen subtable.
        // Find 3/1 subtable offset, then set segCountX2 huge so lookups run past the slice.
        int count = Get16(cmap, 2);
        int subPos = -1;
        for (int i = 0; i < count; i++)
        {
            int rec = 4 + i * 8;
            ushort platform = Get16(cmap, rec);
            ushort encoding = Get16(cmap, rec + 2);
            uint off = FontBytes.U32(cmap, rec + 4);
            if (platform == 3 && encoding == 1)
            {
                subPos = (int)off;
                break;
            }
        }
        Assert.That(subPos, Is.GreaterThan(0));
        // Point the first segment's glyphIdArray far outside the subtable: validation passes
        // (segment arrays still fit) but the 'A' lookup faults inside the slice.
        int segCountX2 = Get16(cmap, subPos + 6);
        int deltaOff = 14 + segCountX2 + 2 + segCountX2;
        // 'A' lives in the segment starting at 32 with rangeOffset 0; switching it to a huge
        // glyphIdArray offset forces the lookup past the end of the slice.
        int emptyRangeSeg = -1;
        int rangeOff = deltaOff + segCountX2;
        for (int s = 0; s < segCountX2 / 2; s++)
        {
            if (Get16(cmap, subPos + rangeOff + s * 2) == 0)
            {
                emptyRangeSeg = s;
                break;
            }
        }
        Assert.That(emptyRangeSeg, Is.GreaterThanOrEqualTo(0));
        Put16(cmap, subPos + rangeOff + emptyRangeSeg * 2, 0xFFFE);
        byte[] final = FontBytes.WithTable(font, "cmap", cmap);
        FontFace face = Load(final);
        // The damaged segment lookup faults inside the slice and must degrade to 0, cached.
        int segCountX2b = Get16(cmap, subPos + 6);
        int startOff = 14 + segCountX2b + 2;
        int damagedChar = Get16(cmap, subPos + startOff + emptyRangeSeg * 2);
        Assert.AreEqual(0, face.GlyphIndex(damagedChar));
        Assert.AreEqual(0, face.GlyphIndex(damagedChar));
    }

    /// <summary>Damaged gpos degrades kerning to zero and caches.</summary>
    [Test]
    public void DamagedGposDegradesKerningToZeroAndCaches()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        var tables = FontBytes.ReadTables(font);
        byte[] gpos = (byte[])tables["GPOS"].Clone();
        // Zero the lookup list count so evaluation faults are avoided differently:
        // instead truncate coverage reads by pointing the kern lookup subtable coverage far out.
        // Simpler: corrupt the first lookup's subtable offset to a huge value.
        int lookupListOff = Get16(gpos, 8);
        int lookupOff = Get16(gpos, lookupListOff + 2 + 1 * 2); // kern lookup (index 1 in Roboto)
        int lookupPos = lookupListOff + lookupOff;
        Put16(gpos, lookupPos + 6, 0xFFFE);
        byte[] final = FontBytes.WithTable(font, "GPOS", gpos);
        FontFace face = Load(final);
        int a = face.GlyphIndex('A');
        int v = face.GlyphIndex('V');
        Assert.AreEqual(0f, face.Kerning(a, v));
        Assert.AreEqual(0f, face.Kerning(a, v));
    }

    /// <summary>Composite bomb fails fast within50 ms.</summary>
    [Test]
    public void CompositeBombFailsFastWithin50Ms()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int accent = probe.GlyphIndex(0x00E9);
        int aGlyph = probe.GlyphIndex('A');
        // Chain: accent -> A repeated via MORE_COMPONENTS 300 times (limit is 256).
        var bytes = new List<byte>();
        void U16(int v) { bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); }
        U16(unchecked((int)0xFFFF));
        for (int i = 0; i < 4; i++) U16(0);
        for (int c = 0; c < 300; c++)
        {
            U16(c < 299 ? 0x0022 : 0x0002);
            U16(aGlyph);
            bytes.Add(0);
            bytes.Add(0);
        }
        byte[] bomb = bytes.ToArray();
        byte[] final = ReplaceGlyph(font, accent, bomb);
        FontFace face = Load(final);
        var stopwatch = Stopwatch.StartNew();
        GlyphOutline outline = face.Outline(accent);
        stopwatch.Stop();
        Assert.That(outline.Contours.Count, Is.EqualTo(0),
            "a composite over the component limit must degrade to an empty outline");
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(50),
            $"bomb glyph took {stopwatch.ElapsedMilliseconds} ms");
    }

    /// <summary>Huge simple glyph degrades to empty.</summary>
    [Test]
    public void HugeSimpleGlyphDegradesToEmpty()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int iGlyph = probe.GlyphIndex('I');
        // One contour claiming 70000 points exceeds the point budget.
        byte[] bad = SimpleHeaderGlyph(1, ExpectedHugeSimpleGlyphDegradesToEmpty, new byte[] { 0x01 });
        byte[] final = ReplaceGlyph(font, iGlyph, bad);
        FontFace face = Load(final);
        var stopwatch = Stopwatch.StartNew();
        GlyphOutline outline = face.Outline(iGlyph);
        stopwatch.Stop();
        Assert.That(outline.Contours.Count, Is.EqualTo(0));
        Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(50));
    }

    /// <summary>Healthy face unaffected by degradation.</summary>
    [Test]
    public void HealthyFaceUnaffectedByDegradation()
    {
        FontFace face = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        Assert.That(face.Kerning(face.GlyphIndex('A'), face.GlyphIndex('V')), Is.LessThan(0f));
        Assert.That(face.GlyphIndex('A'), Is.GreaterThan(0));
        Assert.That(face.Outline(face.GlyphIndex('B')).Contours.Count, Is.EqualTo(3));
    }
}
