#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Reads simple glyph contours.</summary>
internal static class GlyfSimpleReader
{
    private const int FlagOnCurve = 0x01;
    private const int FlagXShort = 0x02;
    private const int FlagYShort = 0x04;
    private const int FlagRepeat = 0x08;
    private const int FlagXIsSameOrPositive = 0x10;
    private const int FlagYIsSameOrPositive = 0x20;

    /// <summary>Reads contours, validating that end points strictly increase.</summary>
    internal static void Read(SfntReader.Slice glyph, int contourCount, List<GlyphPoint[]> contours, GlyphBudget budget, float unitsPerEm)
    {
        if (contourCount == 0)
            return;
        int header = 10;
        glyph.Require(header, contourCount * 2);
        int[] endPts = ReadEndPoints(glyph, header, contourCount);
        int totalPoints = endPts[^1] + 1;
        budget.AddPoints(totalPoints);
        int pos = header + contourCount * 2;
        pos = SkipInstructions(glyph, pos);
        byte[] flags = ReadFlags(glyph, totalPoints, ref pos);
        int[] xs = ReadAxis(glyph, flags, totalPoints, shortFlag: FlagXShort, sameFlag: FlagXIsSameOrPositive, ref pos);
        int[] ys = ReadAxis(glyph, flags, totalPoints, shortFlag: FlagYShort, sameFlag: FlagYIsSameOrPositive, ref pos);
        AddContours(contours, endPts, flags, xs, ys, unitsPerEm);
    }

    /// <summary>Contour end points; each must be greater than the previous (a damaged glyph fails here).</summary>
    private static int[] ReadEndPoints(SfntReader.Slice glyph, int header, int contourCount)
    {
        var endPts = new int[contourCount];
        int previous = -1;
        for (int i = 0; i < contourCount; i++)
        {
            endPts[i] = glyph.U16(header + i * 2);
            if (endPts[i] <= previous)
                throw new FormatException($"glyf: endPts not strictly increasing at contour {i}");
            previous = endPts[i];
        }
        return endPts;
    }

    /// <summary>Skips the optional hinting instructions, which this rasterizer ignores.</summary>
    private static int SkipInstructions(SfntReader.Slice glyph, int pos)
    {
        glyph.Require(pos, 2);
        int instructionLength = glyph.U16(pos);
        pos += 2;
        glyph.Require(pos, instructionLength);
        return pos + instructionLength;
    }

    /// <summary>Per-point flags, expanding the repeat form; excess repeats are cut at the point count.</summary>
    private static byte[] ReadFlags(SfntReader.Slice glyph, int totalPoints, ref int pos)
    {
        var flags = new byte[totalPoints];
        int read = 0;
        while (read < totalPoints)
        {
            glyph.Require(pos, 1);
            byte flag = glyph.U8(pos);
            pos++;
            flags[read++] = flag;
            if ((flag & FlagRepeat) == 0)
                continue;
            glyph.Require(pos, 1);
            int repeat = glyph.U8(pos);
            pos++;
            for (int r = 0; r < repeat && read < totalPoints; r++)
                flags[read++] = flag;
        }
        return flags;
    }

    // One delta decoder serves both axes; the flags differ only in which bits mark short/same values.
    private static int[] ReadAxis(SfntReader.Slice glyph, byte[] flags, int totalPoints, int shortFlag, int sameFlag, ref int pos)
    {
        var values = new int[totalPoints];
        int current = 0;
        for (int i = 0; i < totalPoints; i++)
        {
            byte flag = flags[i];
            if ((flag & shortFlag) != 0)
            {
                glyph.Require(pos, 1);
                int delta = glyph.U8(pos);
                pos++;
                current += (flag & sameFlag) != 0 ? delta : -delta;
            }
            else if ((flag & sameFlag) == 0)
            {
                current += glyph.I16(pos);
                pos += 2;
            }
            values[i] = current;
        }
        return values;
    }

    /// <summary>Splits the flat point arrays into contours, converting design units to em fractions.</summary>
    private static void AddContours(List<GlyphPoint[]> contours, int[] endPts, byte[] flags, int[] xs, int[] ys, float unitsPerEm)
    {
        float scale = 1f / unitsPerEm;
        int startPoint = 0;
        foreach (int endPoint in endPts)
        {
            int count = endPoint - startPoint + 1;
            var points = new GlyphPoint[count];
            for (int i = 0; i < count; i++)
            {
                int idx = startPoint + i;
                points[i] = new GlyphPoint
                {
                    X = xs[idx] * scale,
                    Y = ys[idx] * scale,
                    OnCurve = (flags[idx] & FlagOnCurve) != 0
                };
            }
            contours.Add(points);
            startPoint = endPoint + 1;
        }
    }
}
