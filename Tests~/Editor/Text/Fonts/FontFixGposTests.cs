using System;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Synthetic GPOS tests: default language selection, covered-zero subtables, summed lookups, ValueFormat.</summary>
[TestFixture]
internal class FontFixGposTests
{
    private static readonly int[] ExpectedDefaultLanguageSystemOnly = new[] { 0 };
    private static readonly int[] ExpectedDefaultLanguageSystemOnly2 = new[] { 2 };
    private static readonly int[] ExpectedLookupsSumInIndexOrder = new[] { 2, 2 };
    private static readonly int[] ExpectedExtensionLookupsAreFollowed = new[] { 9 };
    private const int Upem = 2048;
    private static float Em(int units) => units / (float)Upem;
    /// <summary>Load.</summary>
    private static FontFace Load(byte[] font) => FontFace.Load(font, "synthetic.ttf");

    /// <summary>Put16.</summary>
    private static void Put16(byte[] b, int pos, int v) => FontBytes.PutU16(b, pos, v);
    /// <summary>Put s16.</summary>
    private static void PutS16(byte[] b, int pos, int v) => FontBytes.PutI16(b, pos, v);
    /// <summary>Get16.</summary>
    private static ushort Get16(byte[] b, int pos) => FontBytes.U16(b, pos);

    // Builds a minimal GPOS table with the given script/feature/lookup wiring.
    // All offsets are 16-bit except the type-9 extension offset (32-bit).
    private sealed class GposBuilder
    {
        private readonly int _a;
        private readonly int _v;
        internal byte[] Table = Array.Empty<byte>();

        internal GposBuilder(int a, int v) { _a = a; _v = v; }

        // Single format-1 subtable covering (A,V) with the given XAdvance (ValueFormat1=4, ValueFormat2=0).
        internal byte[] SingleFormat1(short xAdvance)
        {
            // subtable: fmt(2) covOff(2)=16 vf1(2)=4 vf2(2)=0 pairSetCount(2)=1 pairSetOff(2)=10
            // coverage at 16: fmt2(2) count(2)=... use format1: fmt,count,glyph
            // pairSet at 10 relative... layout concretely:
            // 0:fmt=1 2:cov=16 4:vf1=4 6:vf2=0 8:count=1 10:pairSetOff=20
            // 12..15: padding (coverage placed at 16 relative to subtable start)
            // coverage(16): fmt=1 count=1 [_a]
            // pairSet(20): count=1 second=_v valueRec=[xAdvance]
            var b = new byte[32];
            Put16(b, 0, 1);
            Put16(b, 2, 16);
            Put16(b, 4, 4);
            Put16(b, 6, 0);
            Put16(b, 8, 1);
            Put16(b, 10, 22);
            Put16(b, 16, 1);
            Put16(b, 18, 1);
            Put16(b, 20, _a);
            // pairSet at 22: count(1), secondGlyph=_v, valueRecord=[xAdvance]
            Put16(b, 22, 1);
            Put16(b, 24, _v);
            PutS16(b, 26, xAdvance);
            return b;
        }

        // Single format-2 subtable: classes {A:1} x {V:1} with ValueFormat1 configurable.
        // Layout: 0:fmt=2 2:cov=... 4:vf1 6:vf2 8:cd1 10:cd2 12:c1c=2 14:c2c=2 matrix@16 (2x2 records)
        internal byte[] SingleFormat2(int vf1, int classRecordBytes)
        {
            // coverage format1 [_a] at 16+4*recordSize; classdefs follow.
            int matrixStart = 16;
            int covPos = matrixStart + 4 * classRecordBytes;
            int cd1Pos = covPos + 6;
            int cd2Pos = cd1Pos + 10;
            var b = new byte[cd2Pos + 10];
            Put16(b, 0, 2);
            Put16(b, 2, covPos);
            Put16(b, 4, vf1);
            Put16(b, 6, 0);
            Put16(b, 8, cd1Pos);
            Put16(b, 10, cd2Pos);
            Put16(b, 12, 2);
            Put16(b, 14, 2);
            // class1=1,class2=1 record at matrixStart + (1*2+1)*recordSize
            int rec = matrixStart + 3 * classRecordBytes;
            // First two bytes of the record mimic a plausible XAdvance when vf1 has no such bit,
            // so a reader ignoring the bit would return a wrong non-zero value.
            PutS16(b, rec, -999);
            Put16(b, covPos, 1);
            Put16(b, covPos + 2, 1);
            Put16(b, covPos + 4, _a);
            // cd1 format1: start=_a count=1 classes=[1]
            Put16(b, cd1Pos, 1);
            Put16(b, cd1Pos + 2, _a);
            Put16(b, cd1Pos + 4, 1);
            Put16(b, cd1Pos + 6, 1);
            Put16(b, cd1Pos + 8, 0);
            // cd2 format1: start=_v count=1 classes=[1]
            Put16(b, cd2Pos, 1);
            Put16(b, cd2Pos + 2, _v);
            Put16(b, cd2Pos + 4, 1);
            Put16(b, cd2Pos + 6, 1);
            Put16(b, cd2Pos + 8, 0);
            return b;
        }

        // Assembles [header][scriptList][featureList][lookupList][lookups...][subtables...].
        // scriptTag: "latn" wired; featureLookupIndices in feature order; subtableBytes per lookup.
        internal static byte[] Assemble(string scriptTag, int[] latnDefaultFeatures, int[] lookupTypes, byte[][] subtableBytes)
        {
            int lookupCount = lookupTypes.Length;
            // Offsets chain: header 10, scriptList, featureList, lookupList, then lookups.
            int scriptListPos = 10;
            int scriptCount = 1;
            int scriptListSize = 2 + scriptCount * 6 + 16; // count + record + script/langSys block
            int featureListPos = scriptListPos + scriptListSize;
            int featureCount = 1;
            int featureListSize = 2 + featureCount * 6 + 4 + lookupCount * 2 + 8;
            int lookupListPos = featureListPos + featureListSize;
            int lookupListSize = 2 + lookupCount * 2;
            int[] lookupOffsets = new int[lookupCount];
            int cursor = lookupListPos + lookupListSize;
            for (int i = 0; i < lookupCount; i++)
            {
                lookupOffsets[i] = cursor - lookupListPos;
                cursor += 6 + subtableBytes[i].Length * 2 + subtableBytes[i].Length;
            }
            var b = new byte[cursor];
            Put16(b, 0, 1);
            Put16(b, 2, 0);
            Put16(b, 4, scriptListPos);
            Put16(b, 6, featureListPos);
            Put16(b, 8, lookupListPos);
            // scriptList
            Put16(b, scriptListPos, scriptCount);
            FontBytes.PutTag(b, scriptListPos + 2, scriptTag);
            Put16(b, scriptListPos + 6, 6);
            int scriptTable = scriptListPos + 8;
            Put16(b, scriptTable, 4);
            Put16(b, scriptTable + 2, 0);
            Put16(b, scriptTable + 4, 0);
            // langSys at scriptTable+4: lookupOrder(0) required(0xFFFF) featureCount indices...
            int langSys = scriptTable + 4;
            Put16(b, langSys, 0);
            Put16(b, langSys + 2, 0xFFFF);
            Put16(b, langSys + 4, latnDefaultFeatures.Length);
            for (int i = 0; i < latnDefaultFeatures.Length; i++)
                Put16(b, langSys + 6 + i * 2, latnDefaultFeatures[i]);
            // featureList: one "kern" feature at record 0 -> feature table at +8
            Put16(b, featureListPos, featureCount);
            FontBytes.PutTag(b, featureListPos + 2, "kern");
            Put16(b, featureListPos + 6, 8);
            int featureTable = featureListPos + 8;
            Put16(b, featureTable, 0);
            Put16(b, featureTable + 2, lookupCount);
            for (int i = 0; i < lookupCount; i++)
                Put16(b, featureTable + 4 + i * 2, i);
            // lookupList + lookups (each: type, flag, subCount, offsets..., subtables)
            Put16(b, lookupListPos, lookupCount);
            int subCursor = lookupListPos + lookupListSize;
            for (int i = 0; i < lookupCount; i++)
            {
                Put16(b, lookupListPos + 2 + i * 2, lookupOffsets[i]);
                int lk = lookupListPos + lookupOffsets[i];
                Put16(b, lk, lookupTypes[i]);
                Put16(b, lk + 2, 0);
                Put16(b, lk + 4, subtableBytes[i].Length > 0 ? 1 : 0);
                int headerBytes = 6 + 2;
                Put16(b, lk + 6, headerBytes);
                Array.Copy(subtableBytes[i], 0, b, lk + headerBytes, subtableBytes[i].Length);
                subCursor = lk + headerBytes + subtableBytes[i].Length;
            }
            return b;
        }
    }

    private static byte[] WithGpos(byte[] gpos) => FontBytes.WithTable(FontBytes.Roboto("RobotoCondensed-Regular.ttf"), "GPOS", gpos);

    /// <summary>Default language system only.</summary>
    [Test]
    public void DefaultLanguageSystemOnly()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        byte[] sub = builder.SingleFormat1(-100);
        // latn script with defaultOff=0 (no default lang sys) but a named lang sys listing kern:
        // after fix the reader must ignore it and find nothing (no DFLT either) -> kerning 0.
        byte[] gpos = GposBuilder.Assemble("latn", ExpectedDefaultLanguageSystemOnly, ExpectedDefaultLanguageSystemOnly2, new[] { sub });
        // Corrupt: zero the defaultOff so only a named system would match.
        var tables = FontBytes.ReadTables(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        _ = tables;
        // Assemble placed scriptTable at 10+8=18, defaultOff at 18. Zero it.
        Put16(gpos, 16, 0);
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(0f).Within(1e-6f),
            "named language systems must not contribute kern lookups");
    }

    /// <summary>Latn without kern falls back to dflt.</summary>
    [Test]
    public void LatnWithoutKernFallsBackToDflt()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        byte[] sub = builder.SingleFormat1(-120);
        // latn has no kern in its default lang sys (empty feature list); DFLT wired below via second script.
        // Build with scriptTag "DFLT" stands in for the DFLT fallback path when latn yields nothing:
        // here latn is present but lists no features, DFLT lists lookup 0.
        byte[] gpos = BuildTwoScripts(builder, sub);
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(Em(-120)).Within(1e-6f));
    }

    /// <summary>Build two scripts.</summary>
    private static byte[] BuildTwoScripts(GposBuilder builder, byte[] sub)
    {
        // header(10) scriptList{latn->s1, DFLT->s2} featureList{kern->lookup0} lookupList{lookup0 type2 sub}
        int scriptListPos = 10;
        int s1Rel = 2 + 2 * 6 + 2; // after count+records, first script table offset from scriptList start... computed absolutely below
        int scriptListSize = 2 + 2 * 6 + 22; // records plus two script/langSys blocks
        int featureListPos = scriptListPos + scriptListSize;
        int featureListSize = 2 + 6 + 4 + 2;
        int lookupListPos = featureListPos + featureListSize;
        int lookupListSize = 2 + 2;
        int lookupPos = lookupListPos + lookupListSize;
        int total = lookupPos + 6 + 2 + sub.Length;
        var b = new byte[total];
        Put16(b, 0, 1);
        Put16(b, 4, scriptListPos);
        Put16(b, 6, featureListPos);
        Put16(b, 8, lookupListPos);
        Put16(b, scriptListPos, 2);
        FontBytes.PutTag(b, scriptListPos + 2, "latn");
        FontBytes.PutTag(b, scriptListPos + 8, "DFLT");
        int s1 = scriptListPos + 2 + 2 * 6;
        int s2 = s1 + 6;
        Put16(b, scriptListPos + 6, s1 - scriptListPos);
        Put16(b, scriptListPos + 12, s2 - scriptListPos);
        // latn script: defaultOff=4, langCount=0; langSys lists featureCount=0 (no kern)
        Put16(b, s1, 4);
        Put16(b, s1 + 2, 0);
        Put16(b, s1 + 4, 0);
        Put16(b, s1 + 4 + 2, 0xFFFF);
        Put16(b, s1 + 4 + 4, 0);
        // DFLT script: defaultOff=4; langSys lists feature 0
        Put16(b, s2, 4);
        Put16(b, s2 + 2, 0);
        Put16(b, s2 + 4, 0);
        Put16(b, s2 + 4 + 2, 0xFFFF);
        Put16(b, s2 + 4 + 4, 1);
        Put16(b, s2 + 4 + 6, 0);
        // featureList
        Put16(b, featureListPos, 1);
        FontBytes.PutTag(b, featureListPos + 2, "kern");
        Put16(b, featureListPos + 6, 8);
        Put16(b, featureListPos + 8, 0);
        Put16(b, featureListPos + 10, 1);
        Put16(b, featureListPos + 12, 0);
        // lookupList
        Put16(b, lookupListPos, 1);
        Put16(b, lookupListPos + 2, lookupPos - lookupListPos);
        Put16(b, lookupPos, 2);
        Put16(b, lookupPos + 2, 0);
        Put16(b, lookupPos + 4, 1);
        Put16(b, lookupPos + 6, 8);
        Array.Copy(sub, 0, b, lookupPos + 8, sub.Length);
        _ = s1Rel;
        return b;
    }

    /// <summary>Covered zero subtable wins within lookup.</summary>
    [Test]
    public void CoveredZeroSubtableWinsWithinLookup()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        // One lookup, two subtables: first covers (A,V) with 0, second would give -300.
        // Covered-zero must win, so the result is 0.
        byte[] zero = builder.SingleFormat1(0);
        byte[] deep = builder.SingleFormat1(-300);
        byte[] both = new byte[zero.Length + deep.Length];
        Array.Copy(zero, 0, both, 0, zero.Length);
        Array.Copy(deep, 0, both, zero.Length, deep.Length);
        // Two-subtable lookup needs a custom assembly: reuse TwoScripts shape with 2 subtables.
        byte[] gpos = AssembleTwoSubtables(builder, zero, deep);
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(0f).Within(1e-6f),
            "first covering subtable wins even when its value is zero");
    }

    /// <summary>Assemble two subtables.</summary>
    private static byte[] AssembleTwoSubtables(GposBuilder builder, byte[] sub0, byte[] sub1)
    {
        int scriptListPos = 10;
        int scriptListSize = 2 + 6 + 16;
        int featureListPos = scriptListPos + scriptListSize;
        int featureListSize = 2 + 6 + 4 + 2;
        int lookupListPos = featureListPos + featureListSize;
        int lookupListSize = 2 + 2;
        int lookupPos = lookupListPos + lookupListSize;
        int total = lookupPos + 6 + 4 + sub0.Length + sub1.Length;
        var b = new byte[total];
        Put16(b, 0, 1);
        Put16(b, 4, scriptListPos);
        Put16(b, 6, featureListPos);
        Put16(b, 8, lookupListPos);
        Put16(b, scriptListPos, 1);
        FontBytes.PutTag(b, scriptListPos + 2, "latn");
        Put16(b, scriptListPos + 6, 6);
        int st = scriptListPos + 8;
        Put16(b, st, 4);
        Put16(b, st + 2, 0);
        Put16(b, st + 4, 0);
        Put16(b, st + 4 + 2, 0xFFFF);
        Put16(b, st + 4 + 4, 1);
        Put16(b, st + 4 + 6, 0);
        Put16(b, featureListPos, 1);
        FontBytes.PutTag(b, featureListPos + 2, "kern");
        Put16(b, featureListPos + 6, 8);
        Put16(b, featureListPos + 8, 0);
        Put16(b, featureListPos + 10, 1);
        Put16(b, featureListPos + 12, 0);
        Put16(b, lookupListPos, 1);
        Put16(b, lookupListPos + 2, lookupPos - lookupListPos);
        Put16(b, lookupPos, 2);
        Put16(b, lookupPos + 2, 0);
        Put16(b, lookupPos + 4, 2);
        Put16(b, lookupPos + 6, 10);
        Put16(b, lookupPos + 8, 10 + sub0.Length);
        Array.Copy(sub0, 0, b, lookupPos + 10, sub0.Length);
        Array.Copy(sub1, 0, b, lookupPos + 10 + sub0.Length, sub1.Length);
        _ = builder;
        return b;
    }

    /// <summary>Lookups sum in index order.</summary>
    [Test]
    public void LookupsSumInIndexOrder()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        byte[] sub0 = builder.SingleFormat1(-100);
        byte[] sub1 = builder.SingleFormat1(-50);
        byte[] gpos = GposBuilder.Assemble("latn", ExpectedDefaultLanguageSystemOnly, ExpectedLookupsSumInIndexOrder, new[] { sub0, sub1 });
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(Em(-150)).Within(1e-6f),
            "kern lookups must add up");
    }

    /// <summary>Format2 without x advance bit reads zero.</summary>
    [Test]
    public void Format2WithoutXAdvanceBitReadsZero()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        // vf1 = 0x0003 (XPlacement|YPlacement), no XAdvance bit: record is 2+2=4 bytes, advance must be 0
        // even though the record bytes hold -999 in the first field.
        byte[] sub = builder.SingleFormat2(0x0003, 4);
        byte[] gpos = GposBuilder.Assemble("latn", ExpectedDefaultLanguageSystemOnly, ExpectedDefaultLanguageSystemOnly2, new[] { sub });
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(0f).Within(1e-6f),
            "format 2 without XAdvance bit must contribute 0, not read other bytes");
    }

    /// <summary>Format2 with x advance bit reads value.</summary>
    [Test]
    public void Format2WithXAdvanceBitReadsValue()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A');
        int v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        // vf1 = 0x0007 (XPlacement|YPlacement|XAdvance): record 6 bytes; XAdvance is third field.
        // The builder placed -999 at offset 0; set third field to -80 explicitly.
        byte[] sub = builder.SingleFormat2(0x0007, 6);
        int rec = 16 + 3 * 6;
        PutS16(sub, rec + 4, -80);
        byte[] gpos = GposBuilder.Assemble("latn", ExpectedDefaultLanguageSystemOnly, ExpectedDefaultLanguageSystemOnly2, new[] { sub });
        FontFace face = Load(WithGpos(gpos));
        Assert.That(face.Kerning(a, v), Is.EqualTo(Em(-80)).Within(1e-6f));
    }

    /// <summary>Extension subtable: format 1, type of the real lookup, 32-bit offset to it.</summary>
    [Test]
    public void ExtensionLookupsAreFollowed()
    {
        FontFace probe = Load(FontBytes.Roboto("RobotoCondensed-Regular.ttf"));
        int a = probe.GlyphIndex('A'), v = probe.GlyphIndex('V');
        var builder = new GposBuilder(a, v);
        byte[] inner = builder.SingleFormat1(-140);
        var extension = new byte[8 + inner.Length];
        Put16(extension, 0, 1);
        Put16(extension, 2, 2);
        Put16(extension, 6, 8);
        inner.CopyTo(extension, 8);
        byte[] gpos = GposBuilder.Assemble("latn", ExpectedDefaultLanguageSystemOnly, ExpectedExtensionLookupsAreFollowed, new[] { extension });
        Assert.That(Load(WithGpos(gpos)).Kerning(a, v), Is.EqualTo(Em(-140)).Within(1e-6f));
    }
}
