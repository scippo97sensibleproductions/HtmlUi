using System;
using System.IO;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Asserting tests for each review fix, using synthetic tables built over the Roboto bytes.</summary>
[TestFixture]
internal class FontFixTests
{
    private const string Regular = "RobotoCondensed-Regular.ttf";
    private const int Upem = 2048;

    /// <summary>Load.</summary>
    private static FontFace Load(byte[] font) => FontFace.Load(font, "synthetic.ttf");
    /// <summary>Roboto.</summary>
    private static byte[] Roboto() => FontBytes.Roboto(Regular);
    /// <summary>Gid.</summary>
    private static int Gid(FontFace face, int codePoint) => face.GlyphIndex(codePoint);
    private static float Em(int units) => units / (float)Upem;

    /// <summary>Put16.</summary>
    private static void Put16(byte[] b, int pos, int v) => FontBytes.PutU16(b, pos, v);
    /// <summary>Put s16.</summary>
    private static void PutS16(byte[] b, int pos, int v) => FontBytes.PutI16(b, pos, v);
    /// <summary>Put32.</summary>
    private static void Put32(byte[] b, int pos, uint v) => FontBytes.PutU32(b, pos, v);
    /// <summary>Get16.</summary>
    private static ushort Get16(byte[] b, int pos) => FontBytes.U16(b, pos);

    // --- Item 1: OS/2 win metrics when hhea is zero ---
    [Test]
    public void WinMetricsUsedWhenHheaZero()
    {
        byte[] font = Roboto();
        var tables = FontBytes.ReadTables(font);
        byte[] os2 = (byte[])tables["OS/2"].Clone();
        Put16(os2, 74, 1900);
        Put16(os2, 76, 500);
        // Typo values and fsSelection bit 7 must be ignored in the win branch.
        PutS16(os2, 68, 1111);
        PutS16(os2, 70, -222);
        PutS16(os2, 72, 33);
        Put16(os2, 62, Get16(os2, 62) | 0x0080);
        byte[] hhea = (byte[])tables["hhea"].Clone();
        PutS16(hhea, 4, 0);
        PutS16(hhea, 6, 0);
        font = FontBytes.WithTable(font, "OS/2", os2);
        font = FontBytes.WithTable(font, "hhea", hhea);
        FontFace face = Load(font);
        Assert.That(face.Ascender, Is.EqualTo(1900f / Upem).Within(1e-6f));
        Assert.That(face.Descender, Is.EqualTo(-500f / Upem).Within(1e-6f));
        Assert.That(face.LineGap, Is.EqualTo(0f).Within(1e-6f));
    }

    /// <summary>Win metrics need78 bytes.</summary>
    [Test]
    public void WinMetricsNeed78Bytes()
    {
        byte[] font = Roboto();
        var tables = FontBytes.ReadTables(font);
        byte[] os2 = new byte[76];
        Array.Copy(tables["OS/2"], os2, 76);
        byte[] hhea = (byte[])tables["hhea"].Clone();
        PutS16(hhea, 4, 0);
        PutS16(hhea, 6, 0);
        font = FontBytes.WithTable(font, "OS/2", os2);
        font = FontBytes.WithTable(font, "hhea", hhea);
        Assert.Throws<FormatException>(() => Load(font));
    }

    /// <summary>Typo metrics still used when fs bit7 set.</summary>
    [Test]
    public void TypoMetricsStillUsedWhenFsBit7Set()
    {
        byte[] font = Roboto();
        var tables = FontBytes.ReadTables(font);
        byte[] os2 = (byte[])tables["OS/2"].Clone();
        PutS16(os2, 68, 1500);
        PutS16(os2, 70, -450);
        PutS16(os2, 72, 60);
        Put16(os2, 62, Get16(os2, 62) | 0x0080);
        font = FontBytes.WithTable(font, "OS/2", os2);
        FontFace face = Load(font);
        Assert.That(face.Ascender, Is.EqualTo(1500f / Upem).Within(1e-6f));
        Assert.That(face.Descender, Is.EqualTo(-450f / Upem).Within(1e-6f));
        Assert.That(face.LineGap, Is.EqualTo(60f / Upem).Within(1e-6f));
    }

    // --- Items 12: CFF scaler ---
    [Test]
    public void CffScalerThrowsExactMessage()
    {
        byte[] font = FontBytes.WithScaler(Roboto(), "OTTO");
        var ex = Assert.Throws<FormatException>(() => Load(font));
        Assert.AreEqual(
            "CFF: OpenType fonts with CFF outlines are not supported; use a TrueType (.ttf) font",
            ex!.Message);
    }

    // --- Item 5: legacy kern table ---
    private static byte[] KernTableBytes(int coverage, int left, int right, short value, int version = 0, int declaredLength = -1)
    {
        int nPairs = 1;
        int pairsBytes = 14 + nPairs * 6;
        int length = declaredLength >= 0 ? declaredLength : pairsBytes;
        var b = new byte[Math.Max(4 + pairsBytes, 4 + length)];
        Put16(b, 0, version);
        Put16(b, 2, 1);
        Put16(b, 4, version);
        Put16(b, 6, length);
        Put16(b, 8, coverage);
        Put16(b, 10, 0);
        Put16(b, 12, 0);
        Put16(b, 4 + 6, 1);
        // searchRange/entrySelector/rangeShift stay zero; the reader binary-searches.
        int pair = 4 + 14;
        Put16(b, pair, left);
        Put16(b, pair + 2, right);
        PutS16(b, pair + 4, value);
        return b;
    }

    /// <summary>Kern with.</summary>
    private static byte[] KernWith(int coverage, short value, int version = 0, int declaredLength = -1)
    {
        byte[] font = Roboto();
        FontFace probe = Load(font);
        int a = Gid(probe, 'A');
        int v = Gid(probe, 'V');
        font = FontBytes.WithoutTable(font, "GPOS");
        font = FontBytes.WithTable(font, "kern", KernTableBytes(coverage, a, v, value, version, declaredLength));
        return font;
    }

    /// <summary>Kern horizontal value used.</summary>
    [Test]
    public void KernHorizontalValueUsed()
    {
        FontFace face = Load(KernWith(0x0001, -200));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(Em(-200)).Within(1e-6f));
    }

    /// <summary>Kern minimum ignored.</summary>
    [Test]
    public void KernMinimumIgnored()
    {
        FontFace face = Load(KernWith(0x0003, -200));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(0f).Within(1e-6f));
    }

    /// <summary>Kern cross stream ignored.</summary>
    [Test]
    public void KernCrossStreamIgnored()
    {
        FontFace face = Load(KernWith(0x0005, -200));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(0f).Within(1e-6f));
    }

    /// <summary>Kern format one ignored.</summary>
    [Test]
    public void KernFormatOneIgnored()
    {
        FontFace face = Load(KernWith(0x0101, -200));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(0f).Within(1e-6f));
    }

    /// <summary>Kern bad version ignored font still loads.</summary>
    [Test]
    public void KernBadVersionIgnoredFontStillLoads()
    {
        FontFace face = Load(KernWith(0x0001, -200, version: 1));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(0f).Within(1e-6f));
        Assert.That(face.UnitsPerEm, Is.EqualTo(Upem));
    }

    /// <summary>Kern only unsupported subtables still loads.</summary>
    [Test]
    public void KernOnlyUnsupportedSubtablesStillLoads()
    {
        FontFace face = Load(KernWith(0x0002, -200));
        Assert.That(face.UnitsPerEm, Is.EqualTo(Upem));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(0f).Within(1e-6f));
    }

    /// <summary>Kern length from pairs when declared overflows.</summary>
    [Test]
    public void KernLengthFromPairsWhenDeclaredOverflows()
    {
        // Declared length 6 would overflow/truncate the pairs; the reader must take size from nPairs.
        FontFace face = Load(KernWith(0x0001, -160, declaredLength: 6));
        Assert.That(face.Kerning(Gid(face, 'A'), Gid(face, 'V')), Is.EqualTo(Em(-160)).Within(1e-6f));
    }
}
