#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Reads glyf outlines as em-space quadratic point sequences.</summary>
internal sealed class GlyfTable
{
    private const int MaxDepth = 8;
    internal const int MaxComponents = 256;
    internal const int MaxPoints = 65536;

    private readonly SfntReader.Slice glyf;
    private readonly int[] loca;
    private readonly float unitsPerEm;

    /// <summary>Holds the glyf slice and the validated glyph offsets.</summary>
    private GlyfTable(SfntReader.Slice glyf, int[] loca, float unitsPerEm)
    {
        this.glyf = glyf;
        this.loca = loca;
        this.unitsPerEm = unitsPerEm;
    }

    /// <summary>Validates loca offsets are non-decreasing and inside glyf before any glyph is read.</summary>
    internal static GlyfTable Parse(SfntReader.Slice glyf, SfntReader.Slice loca, int numGlyphs, int unitsPerEm, int indexToLocFormat)
    {
        long expected = ((long)numGlyphs + 1) * (indexToLocFormat == 0 ? 2 : 4);
        if (loca.Length < expected)
            throw new FormatException("loca: truncated");
        var offsets = new int[numGlyphs + 1];
        for (int i = 0; i <= numGlyphs; i++)
        {
            long value = indexToLocFormat == 0 ? (long)loca.U16(i * 2) * 2 : loca.U32(i * 4);
            if (value < 0 || value > glyf.Length)
                throw new FormatException("loca: offset outside glyf table");
            if (i > 0 && value < offsets[i - 1])
                throw new FormatException("loca: offsets out of order");
            offsets[i] = (int)value;
        }
        return new GlyfTable(glyf, offsets, unitsPerEm);
    }

    /// <summary>Returns one glyph outline; empty and missing glyphs give zero contours.</summary>
    internal GlyphOutline GetOutline(int glyph)
    {
        if (glyph < 0 || glyph >= loca.Length - 1)
            return new GlyphOutline();
        int start = loca[glyph];
        int end = loca[glyph + 1];
        if (start == end)
            return new GlyphOutline();
        SfntReader.Slice slice = glyf.Sub(start, end - start, "glyf");
        var contours = new List<GlyphPoint[]>();
        var budget = new GlyphBudget();
        ReadGlyph(slice, contours, 0, budget);
        return new GlyphOutline { Contours = [.. contours] };
    }

    // Reads one glyph body, recursing into composites with a depth cap to stop cycles.
    private void ReadGlyph(SfntReader.Slice glyph, List<GlyphPoint[]> contours, int depth, GlyphBudget budget)
    {
        if (depth > MaxDepth)
            throw new FormatException("glyf: composite nesting too deep");
        glyph.Require(0, 10);
        short numberOfContours = glyph.I16(0);
        if (numberOfContours >= 0)
            GlyfSimpleReader.Read(glyph, numberOfContours, contours, budget, unitsPerEm);
        else
            ReadComposite(glyph, contours, depth, budget);
    }

    // Places components one by one; point-matching arguments become a zero offset as specified.
    private void ReadComposite(SfntReader.Slice glyph, List<GlyphPoint[]> contours, int depth, GlyphBudget budget)
    {
        int pos = 10;
        bool more = true;
        while (more)
        {
            budget.AddComponent();
            CompositeComponent component = CompositeComponentReader.Read(glyph, ref pos);
            PlaceComponent(component, contours, depth, budget);
            more = component.More;
        }
    }

    /// <summary>Reads a component glyph recursively and appends its contours transformed into place.</summary>
    private void PlaceComponent(CompositeComponent component, List<GlyphPoint[]> contours, int depth, GlyphBudget budget)
    {
        if (component.Glyph < 0 || component.Glyph >= loca.Length - 1)
            throw new FormatException("glyf: composite component out of range");
        int cStart = loca[component.Glyph];
        int cEnd = loca[component.Glyph + 1];
        if (cStart == cEnd)
            return;
        SfntReader.Slice slice = glyf.Sub(cStart, cEnd - cStart, "glyf");
        var nested = new List<GlyphPoint[]>();
        ReadGlyph(slice, nested, depth + 1, budget);
        float emScale = 1f / unitsPerEm;
        float ox = component.Dx * emScale;
        float oy = component.Dy * emScale;
        foreach (GlyphPoint[] contour in nested)
        {
            var moved = new GlyphPoint[contour.Length];
            for (int i = 0; i < contour.Length; i++)
            {
                GlyphPoint p = contour[i];
                moved[i] = new GlyphPoint
                {
                    X = p.X * component.Xx + p.Y * component.Yx + ox,
                    Y = p.X * component.Xy + p.Y * component.Yy + oy,
                    OnCurve = p.OnCurve
                };
            }
            contours.Add(moved);
        }
    }
}
