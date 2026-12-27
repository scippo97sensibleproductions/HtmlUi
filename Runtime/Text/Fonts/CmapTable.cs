#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Code point to glyph mapping from the best cmap subtable, preferring Unicode full repertoire.</summary>
internal sealed class CmapTable
{
    private const int Format4 = 4;
    private const int Format12 = 12;

    private readonly SfntReader.Slice subtable;
    private readonly int format;

    /// <summary>Wraps the chosen subtable slice and its format.</summary>
    private CmapTable(SfntReader.Slice subtable, int format)
    {
        this.subtable = subtable;
        this.format = format;
    }

    /// <summary>Picks 3/10 format 12, then platform 0 format 12, then 3/1 format 4, then platform 0 format 4.</summary>
    internal static CmapTable Parse(SfntReader.Slice cmap)
    {
        cmap.Require(0, 4);
        int count = cmap.U16(2);
        SfntReader.Slice? best = null;
        int bestRank = int.MaxValue;
        int bestFormat = 0;
        for (int i = 0; i < count; i++)
        {
            long rec = 4L + (long)i * 8;
            cmap.Require((int)rec, 8);
            int platform = cmap.U16((int)rec);
            int encoding = cmap.U16((int)rec + 2);
            uint offset = cmap.U32((int)rec + 4);
            if (offset == 0 || offset >= (uint)cmap.Length)
                continue;
            int rel = (int)offset;
            cmap.Require(rel, 2);
            int format = cmap.U16(rel);
            int rank = Rank(platform, encoding, format);
            if (rank < bestRank)
            {
                bestRank = rank;
                bestFormat = format;
                best = cmap.Sub(rel, cmap.Length - rel, "cmap");
            }
        }
        if (best is null)
            throw new FormatException("cmap: no supported subtable");
        SfntReader.Slice table = best.Value;
        try
        {
            if (bestFormat == Format4) ValidateFormat4(table);
            else if (bestFormat == Format12) ValidateFormat12(table);
        }
        catch (FormatException)
        {
            // A truncated preferred subtable must not kill the font when a fallback exists.
            var fallback = FindFallback(cmap, bestFormat);
            if (fallback is not { } fb) throw;
            table = fb.Slice;
            bestFormat = fb.Format;
        }
        return new CmapTable(table, bestFormat);
    }

    /// <summary>Best valid subtable of a different format than <paramref name="excludeFormat"/>, or null.</summary>
    private static (SfntReader.Slice Slice, int Format)? FindFallback(SfntReader.Slice cmap, int excludeFormat)
    {
        int count = cmap.U16(2);
        SfntReader.Slice? best = null;
        int bestRank = int.MaxValue;
        int bestFormat = 0;
        for (int i = 0; i < count; i++)
        {
            long rec = 4L + (long)i * 8;
            if (rec + 8 > cmap.Length) break;
            int platform = cmap.U16((int)rec);
            int encoding = cmap.U16((int)rec + 2);
            uint offset = cmap.U32((int)rec + 4);
            if (offset == 0 || offset >= (uint)cmap.Length) continue;
            int rel = (int)offset;
            if (rel + 2 > cmap.Length) continue;
            int format = cmap.U16(rel);
            if (format == excludeFormat) continue;
            int rank = Rank(platform, encoding, format);
            if (rank >= bestRank) continue;
            var slice = cmap.Sub(rel, cmap.Length - rel, "cmap");
            try
            {
                if (format == Format4) ValidateFormat4(slice);
                else if (format == Format12) ValidateFormat12(slice);
                else continue;
            }
            catch (FormatException) { continue; }
            bestRank = rank;
            bestFormat = format;
            best = slice;
        }
        return best is { } b ? (b, bestFormat) : null;
    }

    // Only formats 4 and 12 are candidates; anything else is not selectable.
    private static int Rank(int platform, int encoding, int format)
    {
        if (format == Format12 && platform == 3 && encoding == 10) return 0;
        if (format == Format12 && platform == 0) return 1;
        if (format == Format4 && platform == 3 && encoding == 1) return 2;
        if (format == Format4 && platform == 0) return 3;
        return int.MaxValue;
    }

    /// <summary>Resolves a code point; unmapped points return 0 (.notdef).</summary>
    internal int GlyphIndex(int codePoint)
    {
        if (format == Format12)
            return LookupFormat12(codePoint);
        return LookupFormat4(codePoint);
    }

    /// <summary>BMP lookup: binary search over segments, then idDelta or the glyph array.</summary>
    private int LookupFormat4(int codePoint)
    {
        SfntReader.Slice t = subtable;
        if (codePoint < 0 || codePoint > 0xFFFF)
            return 0;
        int segCountX2 = t.U16(6);
        int segCount = segCountX2 / 2;
        int endOff = 14;
        int startOff = endOff + segCountX2 + 2;
        int deltaOff = startOff + segCountX2;
        int rangeOff = deltaOff + segCountX2;
        int seg = -1;
        int lo = 0;
        int hi = segCount - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int end = t.U16(endOff + mid * 2);
            if (codePoint <= end)
            {
                seg = mid;
                hi = mid - 1;
            }
            else
            {
                lo = mid + 1;
            }
        }
        if (seg < 0)
            return 0;
        int start = t.U16(startOff + seg * 2);
        if (codePoint < start)
            return 0;
        int delta = t.I16(deltaOff + seg * 2);
        int rangeOffset = t.U16(rangeOff + seg * 2);
        if (rangeOffset == 0)
        {
            int gid = (codePoint + delta) & 0xFFFF;
            if (gid == 0xFFFF)
                gid = 0;
            return gid;
        }
        int glyphPos = rangeOff + seg * 2 + rangeOffset + (codePoint - start) * 2;
        t.Require(glyphPos, 2);
        int stored = t.U16(glyphPos);
        if (stored == 0)
            return 0;
        return (stored + delta) & 0xFFFF;
    }

    /// <summary>Full-range lookup: binary search over the 12-byte groups.</summary>
    private int LookupFormat12(int codePoint)
    {
        SfntReader.Slice t = subtable;
        if (codePoint < 0)
            return 0;
        uint nGroups = t.U32(12);
        long lo = 0;
        long hi = (long)nGroups - 1;
        while (lo <= hi)
        {
            long mid = (lo + hi) / 2;
            int basePos = 16 + (int)mid * 12;
            uint start = t.U32(basePos);
            uint end = t.U32(basePos + 4);
            uint startGlyph = t.U32(basePos + 8);
            if (codePoint < start)
            {
                hi = mid - 1;
            }
            else if (codePoint > end)
            {
                lo = mid + 1;
            }
            else
            {
                long gid = (long)startGlyph + ((long)codePoint - start);
                if (gid < 0 || gid > int.MaxValue)
                    return 0;
                return (int)gid;
            }
        }
        return 0;
    }

    /// <summary>Checks the segment count fits the subtable before any lookup runs.</summary>
    private static void ValidateFormat4(SfntReader.Slice t)
    {
        t.Require(0, 14);
        int segCountX2 = t.U16(6);
        if (segCountX2 == 0)
            throw new FormatException("cmap: invalid format 4 segment count");
        long need = 14L + (long)segCountX2 * 4 + 2;
        if (need > t.Length)
            throw new FormatException("cmap: truncated format 4 subtable");
    }

    /// <summary>Checks the group count fits the subtable.</summary>
    private static void ValidateFormat12(SfntReader.Slice t)
    {
        t.Require(0, 16);
        uint nGroups = t.U32(12);
        long need = 16L + (long)nGroups * 12;
        if (need > t.Length)
            throw new FormatException("cmap: truncated format 12 subtable");
    }
}
