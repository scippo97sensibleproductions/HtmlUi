#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>One loaded TrueType face with cached lookups in em units. Every page loads its own, so it is not made for several threads.</summary>
public sealed class FontFace
{
    private readonly CmapTable cmap;
    private readonly GlyfTable glyf;
    private readonly float[] advances;
    private readonly GposKerning? gpos;
    private readonly KernTable? kern;
    private readonly Dictionary<int, GlyphOutline> outlineCache = [];
    private readonly Dictionary<int, int> glyphCache = [];
    private readonly Dictionary<long, float> kernCache = [];

    private FontFace(string name, CmapTable cmap, GlyfTable glyf, float[] advances, GposKerning? gpos, KernTable? kern,
        int unitsPerEm, in FontMetrics metrics)
    {
        Name = name;
        this.cmap = cmap;
        this.glyf = glyf;
        this.advances = advances;
        this.gpos = gpos;
        this.kern = kern;
        UnitsPerEm = unitsPerEm;
        Ascender = metrics.Ascender;
        Descender = metrics.Descender;
        LineGap = metrics.LineGap;
    }

    /// <summary>Parses a TTF blob; table structure errors throw, damaged entries degrade later.</summary>
    public static FontFace Load(byte[] ttf, string name)
    {
        FontFaceReader reader = FontFaceReader.Open(ttf);
        (int unitsPerEm, int indexToLocFormat) = reader.ReadHead();
        var hhea = reader.ReadHhea();
        int numGlyphs = reader.ReadGlyphCount();
        float[] advances = reader.ReadAdvances(hhea.NumberOfHMetrics, numGlyphs, unitsPerEm);
        FontMetrics metrics = FontMetrics.Choose(hhea.Ascender, hhea.Descender, hhea.LineGap, reader.ReadOs2(), unitsPerEm);
        SfntReader raw = reader.Reader;
        CmapTable cmap = CmapTable.Parse(raw.RequireTable("cmap"));
        GlyfTable glyfTable = GlyfTable.Parse(raw.RequireTable("glyf"), raw.RequireTable("loca"), numGlyphs, unitsPerEm, indexToLocFormat);
        GposKerning? gpos = null;
        if (raw.TryGetTable("GPOS", out SfntReader.Slice gposSlice))
        {
            try { gpos = GposKerning.Parse(gposSlice, unitsPerEm); }
            catch (FormatException) { gpos = null; }
        }
        KernTable? kern = null;
        if (gpos is null && raw.TryGetTable("kern", out SfntReader.Slice kernSlice))
        {
            try { kern = KernTable.Parse(kernSlice, unitsPerEm); }
            catch (FormatException) { kern = null; }
        }
        return new FontFace(name, cmap, glyfTable, advances, gpos, kern, unitsPerEm, metrics);
    }

    /// <summary>Display name for messages.</summary>
    public string Name { get; }

    /// <summary>Design units per em (usually 2048 or 1000); all metrics here are fractions of this.</summary>
    public int UnitsPerEm { get; }

    /// <summary>Ascender as a fraction of em (positive, up).</summary>
    public float Ascender { get; }

    /// <summary>Descender as a fraction of em (negative, down).</summary>
    public float Descender { get; }

    /// <summary>Extra line gap as a fraction of em.</summary>
    public float LineGap { get; }

    /// <summary>True once an entry could not be read, so that a letter or its kerning is missing.</summary>
    public bool IsDamaged { get; private set; }

    /// <summary>Maps a code point to a glyph index; damaged entries and missing points give 0.</summary>
    public int GlyphIndex(int codePoint)
    {
        if (glyphCache.TryGetValue(codePoint, out int cached))
            return cached;
        int result;
        try
        {
            result = cmap.GlyphIndex(codePoint);
        }
        catch (FormatException)
        {
            result = 0;
            IsDamaged = true;
        }
        glyphCache[codePoint] = result;
        return result;
    }

    /// <summary>Advance width of a glyph in em.</summary>
    public float Advance(int glyph)
        => glyph >= 0 && glyph < advances.Length ? advances[glyph] : 0f;

    /// <summary>Pair kerning in em; damaged entries give 0.</summary>
    public float Kerning(int left, int right)
    {
        long key = ((long)left << 32) | (uint)right;
        if (kernCache.TryGetValue(key, out float cached))
            return cached;
        float result;
        try
        {
            result = KerningUncached(left, right);
        }
        catch (FormatException)
        {
            result = 0f;
            IsDamaged = true;
        }
        kernCache[key] = result;
        return result;
    }

    /// <summary>GPOS pair adjustment first, the legacy kern table only without GPOS.</summary>
    private float KerningUncached(int left, int right)
    {
        if (gpos is not null)
            return gpos.Kerning(left, right);
        if (kern is not null)
            return kern.Kerning(left, right);
        return 0f;
    }

    /// <summary>Outline of a glyph in em space, y up; damaged glyphs give an empty outline.</summary>
    public GlyphOutline Outline(int glyph)
    {
        if (outlineCache.TryGetValue(glyph, out GlyphOutline? cached))
            return cached;
        GlyphOutline outline;
        try
        {
            outline = glyf.GetOutline(glyph);
        }
        catch (FormatException)
        {
            outline = new GlyphOutline();
            IsDamaged = true;
        }
        outlineCache[glyph] = outline;
        return outline;
    }
}
