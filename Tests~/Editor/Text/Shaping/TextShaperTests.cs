using System;
using HtmlUi.Text;
using NUnit.Framework;
using Fonts = HtmlUi.Tests.Text.Fonts;

namespace HtmlUi.Tests.Text.Shaping;

/// <summary>Clusters, kerning, spacing and fallback behaviour of TextShaper over real Roboto faces.</summary>
[TestFixture]
internal class TextShaperTests
{
    private static FontFace Regular() => FontFace.Load(Fonts.FontBytes.Roboto("RobotoCondensed-Regular.ttf"), "regular");
    private static FontFace Bold() => FontFace.Load(Fonts.FontBytes.Roboto("RobotoCondensed-Bold.ttf"), "bold");

    /// <summary>Stack.</summary>
    private static FontChain Stack(params FontFace[] faces)
    {
        var lib = new FontLibrary();
        for (int i = 0; i < faces.Length; i++)
            lib.Register("F" + i, 400, false, faces[i]);
        var families = new string[faces.Length];
        for (int i = 0; i < faces.Length; i++) families[i] = "F" + i;
        return lib.Match([.. families], 400, false);
    }

    private static FontChain RobotoStack() => Stack(Regular());

    /// <summary>Advance of.</summary>
    private static float AdvanceOf(FontChain stack, string text, float size = 100f) =>
        TextShaper.Shape(text, 0, text.Length, stack, size, 0f, 0f).Width;

    /// <summary>Advances sum to width.</summary>
    [Test]
    public void AdvancesSumToWidth()
    {
        FontChain stack = RobotoStack();
        FontFace face = stack.Primary;
        var t = TextShaper.Shape("abc", 0, 3, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        float expected = (face.Advance(face.GlyphIndex('a')) + face.Advance(face.GlyphIndex('b'))
            + face.Advance(face.GlyphIndex('c'))) * 100f;
        // Kerning may adjust; without a kern pair the width is the plain sum.
        Assert.AreEqual(expected, t.Width, 0.5f);
        Assert.AreEqual(face.GlyphIndex('a'), t.Glyphs[0].Glyph);
        Assert.AreSame(face, t.Glyphs[0].Face);
    }

    /// <summary>Missing code point shows notdef glyph.</summary>
    [Test]
    public void MissingCodePointShowsNotdefGlyph()
    {
        FontChain stack = RobotoStack();
        // U+10FFFF has no glyph in Roboto: browsers show .notdef (glyph 0), never drop it.
        var t = TextShaper.Shape("a\U0010FFFFb", 0, 4, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        Assert.AreEqual(0, t.Glyphs[1].Glyph);
        Assert.AreSame(stack.Primary, t.Glyphs[1].Face);
        Assert.AreEqual(1, t.Glyphs[1].Cluster);
    }

    /// <summary>Letter spacing added after last glyph too.</summary>
    [Test]
    public void LetterSpacingAddedAfterLastGlyphToo()
    {
        FontChain stack = RobotoStack();
        var plain = TextShaper.Shape("ab", 0, 2, stack, 100f, 0f, 0f);
        var spaced = TextShaper.Shape("ab", 0, 2, stack, 100f, 2f, 0f);
        Assert.AreEqual(plain.Width + 4f, spaced.Width, 1e-3); // after 'a' and after 'b'
        Assert.AreEqual(plain.Glyphs[1].X + 2f, spaced.Glyphs[1].X, 1e-3);
    }

    /// <summary>Word spacing after space and nbsp.</summary>
    [Test]
    public void WordSpacingAfterSpaceAndNbsp()
    {
        FontChain stack = RobotoStack();
        float withSpace = TextShaper.Shape("a b", 0, 3, stack, 100f, 0f, 3f).Width;
        float withNbsp = TextShaper.Shape("a\u00A0b", 0, 3, stack, 100f, 0f, 3f).Width;
        float spaceAdvance = stack.Primary.Advance(stack.Primary.GlyphIndex(' ')) * 100f;
        // "a b" = a + space + b + wordSpacing(3). "ab" includes possible a-b kerning;
        // compare against the shaped "ab" width plus space advance plus word spacing.
        Assert.AreEqual(AdvanceOf(stack, "ab") + spaceAdvance + 3f, withSpace, 1.0f);
        Assert.AreEqual(withSpace, withNbsp, 1.0f);
    }

    /// <summary>Clusters track char indices with surrogates.</summary>
    [Test]
    public void ClustersTrackCharIndicesWithSurrogates()
    {
        FontChain stack = RobotoStack();
        string s = "a\U0001F600b";
        var t = TextShaper.Shape(s, 0, s.Length, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        Assert.AreEqual(0, t.Glyphs[0].Cluster);
        Assert.AreEqual(1, t.Glyphs[1].Cluster);
        Assert.AreEqual(3, t.Glyphs[2].Cluster);
    }

    /// <summary>Sliced shaping uses absolute clusters.</summary>
    [Test]
    public void SlicedShapingUsesAbsoluteClusters()
    {
        FontChain stack = RobotoStack();
        var t = TextShaper.Shape("xxabc", 2, 3, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        Assert.AreEqual(2, t.Glyphs[0].Cluster);
        Assert.AreEqual(4, t.Glyphs[2].Cluster);
    }

    /// <summary>Invisible characters produce no glyph.</summary>
    [Test]
    public void InvisibleCharactersProduceNoGlyph()
    {
        FontChain stack = RobotoStack();
        string s = "a\u00ADb\u200D\uFE0F\u200B\u2060c";
        var t = TextShaper.Shape(s, 0, s.Length, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        Assert.AreEqual(stack.Primary.GlyphIndex('a'), t.Glyphs[0].Glyph);
        Assert.AreEqual(stack.Primary.GlyphIndex('b'), t.Glyphs[1].Glyph);
        Assert.AreEqual(2, t.Glyphs[1].Cluster);
        Assert.AreEqual(s.Length - 1, t.Glyphs[2].Cluster);
    }

    /// <summary>Unpaired surrogate shapes as code point.</summary>
    [Test]
    public void UnpairedSurrogateShapesAsCodePoint()
    {
        FontChain stack = RobotoStack();
        var t = TextShaper.Shape("a\uD800a", 0, 3, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        // Lone surrogate -> U+FFFD -> .notdef in Roboto.
        Assert.AreEqual(stack.Primary.GlyphIndex(0xFFFD), t.Glyphs[1].Glyph);
        Assert.AreEqual(1, t.Glyphs[1].Cluster);
        Assert.AreEqual(2, t.Glyphs[2].Cluster);
    }

    /// <summary>Fallback picks face that has the glyph.</summary>
    [Test]
    public void FallbackPicksFaceThatHasTheGlyph()
    {
        // Primary lacks 'q' after a cmap patch; fallback face (Bold) keeps it.
        byte[] bytes = Fonts.FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        var tables = Fonts.FontBytes.ReadTables(bytes);
        byte[] cmap = PatchOutCodePoint(tables["cmap"], 'q');
        bytes = Fonts.FontBytes.WithTable(bytes, "cmap", cmap);
        FontFace patched = FontFace.Load(bytes, "patched");
        FontFace bold = Bold();
        Assert.AreEqual(0, patched.GlyphIndex('q'));

        FontChain stack = Stack(patched, bold);
        var t = TextShaper.Shape("aqb", 0, 3, stack, 100f, 0f, 0f);
        Assert.AreEqual(3, t.Glyphs.Length);
        Assert.AreSame(patched, t.Glyphs[0].Face);
        Assert.AreSame(bold, t.Glyphs[1].Face);
        Assert.AreSame(patched, t.Glyphs[2].Face);
        Assert.AreEqual(bold.GlyphIndex('q'), t.Glyphs[1].Glyph);
    }

    /// <summary>Kerning not applied across faces.</summary>
    [Test]
    public void KerningNotAppliedAcrossFaces()
    {
        byte[] bytes = Fonts.FontBytes.Roboto("RobotoCondensed-Regular.ttf");
        var tables = Fonts.FontBytes.ReadTables(bytes);
        byte[] cmap = PatchOutCodePoint(tables["cmap"], 'q');
        bytes = Fonts.FontBytes.WithTable(bytes, "cmap", cmap);
        FontFace patched = FontFace.Load(bytes, "patched");
        FontFace bold = Bold();
        FontChain stack = Stack(patched, bold);

        // Width must equal the sum of advances with no kern at the face seams.
        var t = TextShaper.Shape("aqa", 0, 3, stack, 100f, 0f, 0f);
        float expected = (patched.Advance(patched.GlyphIndex('a'))
            + bold.Advance(bold.GlyphIndex('q'))
            + patched.Advance(patched.GlyphIndex('a'))) * 100f;
        Assert.AreEqual(expected, t.Width, 1e-3);
        Assert.AreEqual(patched.Advance(patched.GlyphIndex('a')) * 100f, t.Glyphs[1].X, 1e-3);
    }

    /// <summary>Empty and null inputs yield empty text.</summary>
    [Test]
    public void EmptyAndNullInputsYieldEmptyText()
    {
        FontChain stack = RobotoStack();
        Assert.AreEqual(0, TextShaper.Shape(null, 0, 0, stack, 10f, 0f, 0f).Glyphs.Length);
        Assert.AreEqual(0, TextShaper.Shape("", 0, 0, stack, 10f, 0f, 0f).Glyphs.Length);
        Assert.AreEqual(0f, TextShaper.Shape("abc", 2, 0, stack, 10f, 0f, 0f).Width);
        Assert.AreEqual(0, TextShaper.Shape("abc", 0, 3, null, 10f, 0f, 0f).Glyphs.Length);
    }

    /// <summary>Width is final pen including trailing spacing.</summary>
    [Test]
    public void WidthIsFinalPenIncludingTrailingSpacing()
    {
        FontChain stack = RobotoStack();
        var t = TextShaper.Shape("a ", 0, 2, stack, 100f, 1f, 2f);
        float expected = (stack.Primary.Advance(stack.Primary.GlyphIndex('a'))
            + stack.Primary.Advance(stack.Primary.GlyphIndex(' '))) * 100f + 2f + 2f;
        // letter spacing after both chars (2) + word spacing after space (2)
        Assert.AreEqual(expected, t.Width, 1e-3);
    }

    /// <summary>Returns cmap bytes with one code point removed from every Unicode subtable.</summary>
    private static byte[] PatchOutCodePoint(byte[] cmap, int codePoint)
    {
        byte[] current = cmap;
        bool patched = false;
        int count = Fonts.FontBytes.U16(cmap, 2);
        for (int i = 0; i < count; i++)
        {
            int rec = 4 + i * 8;
            ushort platform = Fonts.FontBytes.U16(current, rec);
            ushort encoding = Fonts.FontBytes.U16(current, rec + 2);
            uint offset = Fonts.FontBytes.U32(current, rec + 4);
            bool unicode = (platform == 3 && encoding is 1 or 10) || platform == 0;
            if (!unicode) continue;
            ushort format = Fonts.FontBytes.U16(current, (int)offset);
            if (format == 4 && PatchFormat4(current, (int)offset, codePoint, out byte[] next))
            {
                current = next;
                patched = true;
            }
            else if (format == 12)
            {
                patched |= PatchFormat12(current, (int)offset, codePoint);
            }
        }
        if (!patched)
            throw new InvalidOperationException($"code point U+{codePoint:X4} not found in cmap subtables");
        return current;
    }

    /// <summary>Patch format4.</summary>
    private static bool PatchFormat4(byte[] cmap, int offset, int codePoint, out byte[] result)
    {
        result = cmap;
        int segCount = Fonts.FontBytes.U16(cmap, offset + 6) / 2;
        int subLen = Fonts.FontBytes.U16(cmap, offset + 2);
        int endBase = offset + 14;
        int startBase = endBase + segCount * 2 + 2;
        int deltaBase = startBase + segCount * 2;
        int rangeBase = deltaBase + segCount * 2;
        int arrBase = offset + 16 + segCount * 8;

        int hit = -1;
        for (int s = 0; s < segCount; s++)
        {
            ushort start = Fonts.FontBytes.U16(cmap, startBase + s * 2);
            ushort end = Fonts.FontBytes.U16(cmap, endBase + s * 2);
            if (start == 0xFFFF || codePoint < start || codePoint > end) continue;
            hit = s;
            break;
        }
        if (hit < 0) return false;

        ushort hStart = Fonts.FontBytes.U16(cmap, startBase + hit * 2);
        ushort hEnd = Fonts.FontBytes.U16(cmap, endBase + hit * 2);
        ushort hRange = Fonts.FontBytes.U16(cmap, rangeBase + hit * 2);
        if (hRange != 0)
        {
            int glyphPos = rangeBase + hit * 2 + hRange + (codePoint - hStart) * 2;
            Fonts.FontBytes.PutU16(cmap, glyphPos, 0);
            return true;
        }

        // Pure idDelta segment: rebuild with segCount+2 (split into up to three
        // pieces around the code point, whose middle piece maps to glyph 0).
        int pieces = (codePoint > hStart ? 1 : 0) + 1 + (codePoint < hEnd ? 1 : 0);
        int newSeg = segCount + pieces - 1;
        int headerBytes = 16 + newSeg * 8;
        int glyphBytes = subLen - (16 + segCount * 8);
        byte[] rebuilt = new byte[headerBytes + glyphBytes];
        Array.Copy(cmap, arrBase, rebuilt, headerBytes, glyphBytes);
        int growth = headerBytes - (16 + segCount * 8);

        Fonts.FontBytes.PutU16(rebuilt, 0, 4);
        Fonts.FontBytes.PutU16(rebuilt, 2, rebuilt.Length);
        Fonts.FontBytes.PutU16(rebuilt, 6, newSeg * 2);
        int pow2 = 1;
        while (pow2 * 2 <= newSeg) pow2 *= 2;
        Fonts.FontBytes.PutU16(rebuilt, 8, pow2 * 2);
        Fonts.FontBytes.PutU16(rebuilt, 10, (byte)System.Numerics.BitOperations.Log2((uint)pow2));
        Fonts.FontBytes.PutU16(rebuilt, 12, newSeg * 2 - pow2 * 2);

        int nEnd = 14, nStart = nEnd + newSeg * 2 + 2, nDelta = nStart + newSeg * 2, nRange = nDelta + newSeg * 2;
        int w = 0;
        for (int s = 0; s < segCount; s++)
        {
            ushort st = Fonts.FontBytes.U16(cmap, startBase + s * 2);
            ushort en = Fonts.FontBytes.U16(cmap, endBase + s * 2);
            short dl = Fonts.FontBytes.I16(cmap, deltaBase + s * 2);
            ushort ro = Fonts.FontBytes.U16(cmap, rangeBase + s * 2);
            ushort adjRo = ro == 0 ? (ushort)0 : (ushort)(ro + growth);
            if (s != hit)
            {
                WriteSeg(rebuilt, w++, nEnd, nStart, nDelta, nRange, st, en, dl, adjRo);
                continue;
            }
            if (codePoint > st)
                WriteSeg(rebuilt, w++, nEnd, nStart, nDelta, nRange, st, (ushort)(codePoint - 1), dl, adjRo);
            WriteSeg(rebuilt, w++, nEnd, nStart, nDelta, nRange, (ushort)codePoint, (ushort)codePoint, (short)((0 - codePoint) & 0xFFFF), 0);
            if (codePoint < en)
                WriteSeg(rebuilt, w++, nEnd, nStart, nDelta, nRange, (ushort)(codePoint + 1), en, dl, adjRo);
        }

        int deltaLen = rebuilt.Length - subLen;
        byte[] grown = new byte[cmap.Length + deltaLen];
        Array.Copy(cmap, 0, grown, 0, offset);
        Array.Copy(rebuilt, 0, grown, offset, rebuilt.Length);
        Array.Copy(cmap, offset + subLen, grown, offset + rebuilt.Length, cmap.Length - offset - subLen);
        int count2 = Fonts.FontBytes.U16(cmap, 2);
        for (int i = 0; i < count2; i++)
        {
            int rec = 4 + i * 8;
            uint off = Fonts.FontBytes.U32(cmap, rec + 4);
            if ((long)off > offset)
                Fonts.FontBytes.PutU32(grown, rec + 4, off + (uint)deltaLen);
        }
        result = grown;
        return true;
    }

    /// <summary>Write seg.</summary>
    private static void WriteSeg(byte[] buf, int idx, int nEnd, int nStart, int nDelta, int nRange, ushort st, ushort en, short dl, ushort ro)
    {
        Fonts.FontBytes.PutU16(buf, nEnd + idx * 2, en);
        Fonts.FontBytes.PutU16(buf, nStart + idx * 2, st);
        Fonts.FontBytes.PutI16(buf, nDelta + idx * 2, dl);
        Fonts.FontBytes.PutU16(buf, nRange + idx * 2, ro);
    }

    /// <summary>Patch format12.</summary>
    private static bool PatchFormat12(byte[] cmap, int offset, int codePoint)
    {
        uint groups = Fonts.FontBytes.U32(cmap, offset + 12);
        for (uint g = 0; g < groups; g++)
        {
            int rec = offset + 16 + (int)g * 12;
            uint start = Fonts.FontBytes.U32(cmap, rec);
            uint end = Fonts.FontBytes.U32(cmap, rec + 4);
            if ((uint)codePoint < start || (uint)codePoint > end) continue;
            if (codePoint > start)
                Fonts.FontBytes.PutU32(cmap, rec, (uint)codePoint + 1);
            else if (codePoint < end)
                Fonts.FontBytes.PutU32(cmap, rec + 4, (uint)codePoint - 1);
            else
                Fonts.FontBytes.PutU32(cmap, rec + 8, 0);
            return true;
        }
        return false;
    }
}
