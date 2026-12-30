using System;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>CSS weight order and cmap candidate selection tests with synthetic tables.</summary>
[TestFixture]
internal class FontFixLibraryCmapTests
{
    /// <summary>Load.</summary>
    private static FontFace Load(byte[] font) => FontFace.Load(font, "synthetic.ttf");
    private static FontFace Regular() => Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
    private static FontFace Bold() => Load(FontBytes.Roboto("RobotoCondensed-Bold.ttf"));
    private static FontFace BoldItalic() => Load(FontBytes.Roboto("RobotoCondensed-BoldItalic.ttf"));

    /// <summary>Put16.</summary>
    private static void Put16(byte[] b, int pos, int v) => FontBytes.PutU16(b, pos, v);
    /// <summary>Put s16.</summary>
    private static void PutS16(byte[] b, int pos, int v) => FontBytes.PutI16(b, pos, v);
    /// <summary>Put32.</summary>
    private static void Put32(byte[] b, int pos, uint v) => FontBytes.PutU32(b, pos, v);

    // Item 10: requested 400 with faces 300 and 600 must pick 300 (below before above-500).
    [Test]
    public void Weight400PrefersBelowOverAbove500()
    {
        FontFace w300 = Regular();
        FontFace w600 = Bold();
        var library = new FontLibrary();
        library.Register("W", 300, false, w300);
        library.Register("W", 600, false, w600);
        Assert.AreSame(w300, library.Match(["W"], 400, false).Primary,
            "400..500 order: up-to-500 ascending, then below descending, then above 500");
    }

    /// <summary>Weight400 prefers500 over below.</summary>
    [Test]
    public void Weight400Prefers500OverBelow()
    {
        FontFace w300 = Regular();
        FontFace w500 = Bold();
        var library = new FontLibrary();
        library.Register("W", 300, false, w300);
        library.Register("W", 500, false, w500);
        Assert.AreSame(w500, library.Match(["W"], 400, false).Primary);
    }

    /// <summary>Weight450 order.</summary>
    [Test]
    public void Weight450Order()
    {
        FontFace w400 = Regular();
        FontFace w500 = Bold();
        FontFace w600 = BoldItalic();
        var library = new FontLibrary();
        library.Register("W", 400, false, w400);
        library.Register("W", 500, false, w500);
        library.Register("W", 600, false, w600);
        // 450: 500 (up to 500 ascending) beats 400 (below) and 600 (above 500).
        Assert.AreSame(w500, library.Match(["W"], 450, false).Primary);
    }

    /// <summary>Weight below400 descending then ascending.</summary>
    [Test]
    public void WeightBelow400DescendingThenAscending()
    {
        FontFace w200 = Regular();
        FontFace w300 = Bold();
        FontFace w500 = BoldItalic();
        var library = new FontLibrary();
        library.Register("W", 200, false, w200);
        library.Register("W", 300, false, w300);
        library.Register("W", 500, false, w500);
        // Requested 250: below descending picks 200 before above picks 300? No: below first means 200 wins over 300.
        Assert.AreSame(w200, library.Match(["W"], 250, false).Primary);
        // Requested 350: below picks 300.
        Assert.AreSame(w300, library.Match(["W"], 350, false).Primary);
    }

    /// <summary>Weight above500 ascending then descending.</summary>
    [Test]
    public void WeightAbove500AscendingThenDescending()
    {
        FontFace w400 = Regular();
        FontFace w600 = Bold();
        FontFace w800 = BoldItalic();
        var library = new FontLibrary();
        library.Register("W", 400, false, w400);
        library.Register("W", 600, false, w600);
        library.Register("W", 800, false, w800);
        Assert.AreSame(w600, library.Match(["W"], 550, false).Primary);
        // 900: no face above, so below descending picks 800.
        Assert.AreSame(w800, library.Match(["W"], 900, false).Primary);
    }

    // Minimal format 4 subtable mapping 'A'(65)->gid 9001, 'B'(66)->9002 via idDelta, sentinel FFFF.
    private static byte[] Format4Table()
    {
        // Segments: [65,66] delta = 9001-65=8936 (mod 65536), [FFFF,FFFF] delta=1.
        int segCount = 2;
        int segCountX2 = segCount * 2;
        int length = 14 + segCountX2 * 4 + 2;
        var b = new byte[length];
        Put16(b, 0, 4);
        Put16(b, 2, length);
        Put16(b, 4, 0);
        Put16(b, 6, segCountX2);
        // endCodes at 14
        Put16(b, 14, 66);
        Put16(b, 16, 0xFFFF);
        // reservedPad at 14+segCountX2=18
        int startOff = 20;
        // startCodes at 20
        Put16(b, startOff, 65);
        Put16(b, startOff + 2, 0xFFFF);
        int deltaOff = startOff + segCountX2;
        PutS16(b, deltaOff, 9001 - 65);
        PutS16(b, deltaOff + 2, 1);
        int rangeOff = deltaOff + segCountX2;
        Put16(b, rangeOff, 0);
        Put16(b, rangeOff + 2, 0);
        return b;
    }

    /// <summary>Format14 table.</summary>
    private static byte[] Format14Table()
    {
        var b = new byte[16];
        Put16(b, 0, 14);
        Put16(b, 2, 16);
        return b;
    }

    private static byte[] CmapWith(params (int platform, int encoding, byte[] subtable)[] entries)
    {
        int header = 4 + entries.Length * 8;
        int total = header;
        foreach (var e in entries)
            total += e.subtable.Length;
        var b = new byte[total];
        Put16(b, 0, 0);
        Put16(b, 2, entries.Length);
        int offset = header;
        for (int i = 0; i < entries.Length; i++)
        {
            int rec = 4 + i * 8;
            Put16(b, rec, entries[i].platform);
            Put16(b, rec + 2, entries[i].encoding);
            Put32(b, rec + 4, (uint)offset);
            Array.Copy(entries[i].subtable, 0, b, offset, entries[i].subtable.Length);
            offset += entries[i].subtable.Length;
        }
        return b;
    }

    /// <summary>Cmap format14 under platform0 is not candidate.</summary>
    [Test]
    public void CmapFormat14UnderPlatform0IsNotCandidate()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        byte[] cmap = CmapWith((0, 5, Format14Table()), (3, 1, Format4Table()));
        font = FontBytes.WithTable(font, "cmap", cmap);
        FontFace face = Load(font);
        Assert.AreEqual(9001, face.GlyphIndex('A'),
            "format 14 under platform 0 must be skipped; the 3/1 format 4 wins");
        Assert.AreEqual(9002, face.GlyphIndex('B'));
    }

    /// <summary>Cmap no candidate throws.</summary>
    [Test]
    public void CmapNoCandidateThrows()
    {
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        byte[] cmap = CmapWith((0, 5, Format14Table()));
        font = FontBytes.WithTable(font, "cmap", cmap);
        var ex = Assert.Throws<FormatException>(() => Load(font));
        Assert.That(ex!.Message, Does.Contain("cmap: no supported subtable"));
    }

    /// <summary>Cmap prefers platform0 format12 over31 format4.</summary>
    [Test]
    public void CmapPrefersPlatform0Format12Over31Format4()
    {
        // Format 12: one group 'A'->7777.
        byte[] f12 = new byte[16 + 12];
        Put16(f12, 0, 12);
        Put16(f12, 2, 0);
        Put32(f12, 4, 28);
        Put32(f12, 8, 0);
        Put32(f12, 12, 1);
        Put32(f12, 16, 65);
        Put32(f12, 20, 65);
        Put32(f12, 24, 7777);
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        byte[] cmap = CmapWith((3, 1, Format4Table()), (0, 4, f12));
        font = FontBytes.WithTable(font, "cmap", cmap);
        FontFace face = Load(font);
        Assert.AreEqual(7777, face.GlyphIndex('A'),
            "order: 3/10 fmt12, platform0 fmt12, 3/1 fmt4, platform0 fmt4");
    }

    /// <summary>Cmap prefers310 format12 over platform0 format12.</summary>
    [Test]
    public void CmapPrefers310Format12OverPlatform0Format12()
    {
        byte[] f12a = new byte[28];
        Put16(f12a, 0, 12);
        Put32(f12a, 12, 1);
        Put32(f12a, 16, 65);
        Put32(f12a, 20, 65);
        Put32(f12a, 24, 1111);
        byte[] f12b = new byte[28];
        Put16(f12b, 0, 12);
        Put32(f12b, 12, 1);
        Put32(f12b, 16, 65);
        Put32(f12b, 20, 65);
        Put32(f12b, 24, 2222);
        byte[] font = FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        byte[] cmap = CmapWith((0, 4, f12a), (3, 10, f12b));
        font = FontBytes.WithTable(font, "cmap", cmap);
        FontFace face = Load(font);
        Assert.AreEqual(2222, face.GlyphIndex('A'));
    }
}
