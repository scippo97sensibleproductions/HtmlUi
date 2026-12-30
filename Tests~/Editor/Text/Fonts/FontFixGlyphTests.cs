using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Synthetic glyf mutation tests for composite args, the 2x2 matrix, and endPts validation.</summary>
[TestFixture]
internal class FontFixGlyphTests
{
    private static readonly int[] ExpectedOnePointGlyph = new[] { 0 };
    private static readonly int[] ExpectedEndPtsMustIncrease = new[] { 0, 0 };
    private static readonly int[] ExpectedEndPtsDecreasingDegradesToEmpty = new[] { 5, 2 };
    private const int Upem = 2048;

    /// <summary>Load.</summary>
    private static FontFace Load(byte[] font) => FontFace.Load(font, "synthetic.ttf");
    private static float Em(int units) => units / (float)Upem;

    /// <summary>Put16.</summary>
    private static void Put16(byte[] b, int pos, int v) => FontBytes.PutU16(b, pos, v);
    /// <summary>Put s16.</summary>
    private static void PutS16(byte[] b, int pos, int v) => FontBytes.PutI16(b, pos, v);
    /// <summary>Get16.</summary>
    private static ushort Get16(byte[] b, int pos) => FontBytes.U16(b, pos);

    /// <summary>Simple glyph.</summary>
    private static byte[] SimpleGlyph(int contourCount, int[] endPts, byte[] flagsAndRest)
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

    /// <summary>One point glyph.</summary>
    private static byte[] OnePointGlyph()
    {
        // One on-curve point at (100, 200): flag 0x37 (on-curve, x/y-short, same-or-positive),
        // deltas 100 and 200 as single bytes; total 17 bytes, padded even by the installer.
        return SimpleGlyph(1, ExpectedOnePointGlyph, new byte[] { 0x37, 100, 200 });
    }

    /// <summary>Composite glyph.</summary>
    private static byte[] CompositeGlyph(int component, int flags, byte[] args, byte[] scales)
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

    /// <summary>Scale bytes.</summary>
    private static byte[] ScaleBytes(params int[] f2dot14)
    {
        var bytes = new byte[f2dot14.Length * 2];
        for (int i = 0; i < f2dot14.Length; i++)
            PutS16(bytes, i * 2, f2dot14[i]);
        return bytes;
    }

    /// <summary>Reads bytes from a buffer.</summary>
    private static byte[] Read(byte[] b, int start, int len)
    {
        var r = new byte[len];
        Array.Copy(b, start, r, 0, len);
        return r;
    }

    /// <summary>Font with glyph.</summary>
    private static byte[] FontWithGlyph(int glyphId, byte[] glyphBytes)
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        var tables = FontBytes.ReadTables(font);
        byte[] locaBytes = tables["loca"];
        byte[] glyfBytes = tables["glyf"];
        int start = Get16(locaBytes, glyphId * 2) * 2;
        int end = Get16(locaBytes, (glyphId + 1) * 2) * 2;
        int oldLen = end - start;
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
        int paddedLen = glyphBytes.Length + (glyphBytes.Length % 2 == 1 ? 1 : 0);
        int delta = paddedLen - oldLen;
        for (int i = glyphId + 1; i < loca.Length; i++)
            loca[i] += delta;
        var newLoca = new byte[loca.Length * 2];
        for (int i = 0; i < loca.Length; i++)
            Put16(newLoca, i * 2, loca[i] / 2);
        tables["loca"] = newLoca;
        tables["glyf"] = grown.ToArray();
        // Rebuild via WithTable twice keeps the generic builder exercised.
        byte[] result = FontBytes.WithTable(font, "glyf", tables["glyf"]);
        result = FontBytes.WithTable(result, "loca", newLoca);
        return result;
    }

    /// <summary>First point.</summary>
    private static GlyphPoint FirstPoint(FontFace face, int glyph)
    {
        GlyphOutline outline = face.Outline(glyph);
        Assert.That(outline.Contours.Count, Is.GreaterThan(0));
        Assert.That(outline.Contours[0].Count, Is.GreaterThan(0));
        return outline.Contours[0][0];
    }

    /// <summary>Signed byte composite args.</summary>
    [Test]
    public void SignedByteCompositeArgs()
    {
        // Component is glyph 1 (.notdef replaced by one-point glyph is overkill; use 'A' glyph 37's
        // replacement below as the one-point component by installing a composite into é (675)).
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int accent = probe.GlyphIndex(0x00E9);
        // Install one-point glyph at 37, then composite referencing it into é with sbyte args (-10, 20).
        byte[] withPoint = FontWithGlyph(37, OnePointGlyph());
        FontFace probe2 = Load(withPoint);
        GlyphPoint basePoint = FirstPoint(probe2, 37);
        Assert.That(basePoint.X, Is.EqualTo(Em(100)).Within(1e-6f));
        Assert.That(basePoint.Y, Is.EqualTo(Em(200)).Within(1e-6f));

        // flags: ARGS_ARE_XY (0x0002), no MORE, no scale. Args are sbytes -10, 20.
        byte[] composite = CompositeGlyph(37, 0x0002, new byte[] { 0xF6, 20 }, Array.Empty<byte>());
        byte[] final = FontWithGlyphOnTop(withPoint, accent, composite);
        FontFace face = Load(final);
        GlyphPoint moved = FirstPoint(face, accent);
        Assert.That(moved.X, Is.EqualTo(Em(100 - 10)).Within(1e-6f), "byte 0xF6 must read as -10, not 246");
        Assert.That(moved.Y, Is.EqualTo(Em(200 + 20)).Within(1e-6f));
    }

    /// <summary>Composite2x2 matrix order.</summary>
    [Test]
    public void Composite2x2MatrixOrder()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int accent = probe.GlyphIndex(0x00E9);
        byte[] withPoint = FontWithGlyph(37, OnePointGlyph());
        // File order: xscale=1.5, scale01=0.5, scale10=0.25, yscale=1.0 (F2Dot14 range is under 2).
        // x' = 1.5*x + 0.25*y, y' = 0.5*x + 1.0*y. Point (100,200) -> (150+50, 50+200) = (200, 250).
        byte[] composite = CompositeGlyph(37, 0x0002 | 0x0080,
            new byte[] { 0, 0 }, ScaleBytes(24576, 8192, 4096, 16384));
        byte[] final = FontWithGlyphOnTop(withPoint, accent, composite);
        FontFace face = Load(final);
        GlyphPoint moved = FirstPoint(face, accent);
        Assert.That(moved.X, Is.EqualTo(Em(200)).Within(1e-6f));
        Assert.That(moved.Y, Is.EqualTo(Em(250)).Within(1e-6f));
    }

    /// <summary>End pts must increase.</summary>
    [Test]
    public void EndPtsMustIncrease()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int iGlyph = probe.GlyphIndex('I');
        // Two contours both ending at point 0: not strictly increasing.
        // The facade degrades a damaged glyph to an empty outline instead of throwing.
        byte[] bad = SimpleGlyph(2, ExpectedEndPtsMustIncrease, new byte[] { 0x37, 10, 10 });
        byte[] final = FontWithGlyphOnTop(font, iGlyph, bad);
        Assert.That(Load(final).Outline(iGlyph).Contours.Count, Is.EqualTo(0));
    }

    /// <summary>End pts decreasing degrades to empty.</summary>
    [Test]
    public void EndPtsDecreasingDegradesToEmpty()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        FontFace probe = Load(font);
        int iGlyph = probe.GlyphIndex('I');
        byte[] bad = SimpleGlyph(2, ExpectedEndPtsDecreasingDegradesToEmpty, new byte[] { 0x37, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 });
        byte[] final = FontWithGlyphOnTop(font, iGlyph, bad);
        Assert.That(Load(final).Outline(iGlyph).Contours.Count, Is.EqualTo(0));
    }

    /// <summary>Font with glyph on top.</summary>
    private static byte[] FontWithGlyphOnTop(byte[] font, int glyphId, byte[] glyphBytes)
    {
        var tables = FontBytes.ReadTables(font);
        byte[] locaBytes = tables["loca"];
        byte[] glyfBytes = tables["glyf"];
        int start = Get16(locaBytes, glyphId * 2) * 2;
        int end = Get16(locaBytes, (glyphId + 1) * 2) * 2;
        int oldLen = end - start;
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
        result = FontBytes.WithTable(result, "loca", newLoca);
        _ = oldLen;
        return result;
    }
}
