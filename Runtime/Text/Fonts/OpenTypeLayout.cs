#nullable enable
namespace HtmlUi.Text;

/// <summary>Reads coverage and class definition tables with binary search over sorted ranges.</summary>
internal static class OpenTypeLayout
{
    /// <summary>Finds the coverage index of a glyph, or -1 when uncovered.</summary>
    internal static long CoverageIndex(SfntReader.Slice coverage, int glyph)
    {
        coverage.Require(0, 4);
        int format = coverage.U16(0);
        if (format == 1)
            return CoverageFormat1(coverage, glyph);
        if (format == 2)
            return CoverageFormat2(coverage, glyph);
        return -1;
    }

    // Format 1 glyphs are sorted ascending, so the index is a binary search.
    private static long CoverageFormat1(SfntReader.Slice coverage, int glyph)
    {
        int count = coverage.U16(2);
        int lo = 0;
        int hi = count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            coverage.Require(4 + mid * 2, 2);
            int candidate = coverage.U16(4 + mid * 2);
            if (candidate == glyph)
                return mid;
            if (candidate < glyph)
                lo = mid + 1;
            else
                hi = mid - 1;
        }
        return -1;
    }

    // Format 2 ranges are sorted by start glyph.
    private static long CoverageFormat2(SfntReader.Slice coverage, int glyph)
    {
        int count = coverage.U16(2);
        int lo = 0;
        int hi = count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int rec = 4 + mid * 6;
            coverage.Require(rec, 6);
            int start = coverage.U16(rec);
            int end = coverage.U16(rec + 2);
            if (glyph < start)
            {
                hi = mid - 1;
            }
            else if (glyph > end)
            {
                lo = mid + 1;
            }
            else
            {
                int startIndex = coverage.U16(rec + 4);
                return (long)startIndex + (glyph - start);
            }
        }
        return -1;
    }

    /// <summary>Returns the class of a glyph, defaulting to class 0 outside the ranges.</summary>
    internal static int ClassDefValue(SfntReader.Slice classDef, int glyph)
    {
        classDef.Require(0, 2);
        int format = classDef.U16(0);
        if (format == 1)
            return ClassDefFormat1(classDef, glyph);
        if (format == 2)
            return ClassDefFormat2(classDef, glyph);
        return 0;
    }

    /// <summary>Format 1: one contiguous run of glyphs with a class array.</summary>
    private static int ClassDefFormat1(SfntReader.Slice classDef, int glyph)
    {
        classDef.Require(2, 6);
        int startGlyph = classDef.U16(2);
        int count = classDef.U16(4);
        if (glyph < startGlyph || glyph >= startGlyph + count)
            return 0;
        classDef.Require(6 + (glyph - startGlyph) * 2, 2);
        return classDef.U16(6 + (glyph - startGlyph) * 2);
    }

    // Format 2 ranges are sorted by start glyph.
    private static int ClassDefFormat2(SfntReader.Slice classDef, int glyph)
    {
        classDef.Require(0, 4);
        int count = classDef.U16(2);
        int lo = 0;
        int hi = count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int rec = 4 + mid * 6;
            classDef.Require(rec, 6);
            int start = classDef.U16(rec);
            int end = classDef.U16(rec + 2);
            if (glyph < start)
            {
                hi = mid - 1;
            }
            else if (glyph > end)
            {
                lo = mid + 1;
            }
            else
            {
                return classDef.U16(rec + 4);
            }
        }
        return 0;
    }
}
