#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Reads the legacy kern table, used only when GPOS has no kern feature.</summary>
internal sealed class KernTable
{
    private readonly SfntReader.Slice[] subtables;
    private readonly float unitsPerEm;

    /// <summary>Holds the usable subtables.</summary>
    private KernTable(SfntReader.Slice[] subtables, float unitsPerEm)
    {
        this.subtables = subtables;
        this.unitsPerEm = unitsPerEm;
    }

    /// <summary>Keeps only horizontal, non-minimum, non-cross-stream format 0 subtables; other versions are ignored.</summary>
    internal static KernTable? Parse(SfntReader.Slice kern, float unitsPerEm)
    {
        kern.Require(0, 4);
        if (kern.U16(0) != 0)
            return null;
        int nTables = kern.U16(2);
        var subtables = new List<SfntReader.Slice>();
        long pos = 4;
        for (int i = 0; i < nTables; i++)
        {
            kern.Require((int)pos, 6);
            int version = kern.U16((int)pos);
            int length = kern.U16((int)pos + 2);
            int coverage = kern.U16((int)pos + 4);
            long subtableSize = FormatOf(coverage) == 0 ? SizeFromPairs(kern, pos) : length;
            if (subtableSize < 6 || pos + subtableSize > kern.Length)
                throw new FormatException("kern: truncated subtable");
            if (IsUsable(version, coverage))
            {
                SfntReader.Slice sub = kern.Sub((int)pos, (int)subtableSize, "kern");
                ValidateFormat0(sub);
                subtables.Add(sub);
            }
            pos += subtableSize;
        }
        return subtables.Count == 0 ? null : new KernTable(subtables.ToArray(), unitsPerEm);
    }

    /// <summary>Large tables overflow the 16-bit length field, so format 0 is measured by its number of pairs.</summary>
    private static long SizeFromPairs(SfntReader.Slice kern, long pos)
    {
        kern.Require((int)pos, 8);
        return 14L + (long)kern.U16((int)pos + 6) * 6;
    }

    private static int FormatOf(int coverage) => (coverage >> 8) & 0xFF;

    /// <summary>Version 0, format 0, horizontal, not minimum, not cross-stream.</summary>
    private static bool IsUsable(int version, int coverage)
    {
        // Only horizontal, non-minimum, non-cross-stream format 0 subtables apply to horizontal text.
        return version == 0
            && FormatOf(coverage) == 0
            && (coverage & 0x0001) != 0
            && (coverage & 0x0002) == 0
            && (coverage & 0x0004) == 0;
    }

    /// <summary>Returns the first kern value covering the pair, or 0.</summary>
    internal float Kerning(int left, int right)
    {
        foreach (SfntReader.Slice sub in subtables)
        {
            float value = LookupFormat0(sub, left, right);
            if (value != 0f)
                return value;
        }
        return 0f;
    }

    /// <summary>Binary search over the sorted pair records of one format 0 subtable.</summary>
    private float LookupFormat0(SfntReader.Slice sub, int left, int right)
    {
        sub.Require(6, 8);
        int nPairs = sub.U16(6);
        int key = (left << 16) | right;
        int lo = 0;
        int hi = nPairs - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int rec = 14 + mid * 6;
            int pair = (sub.U16(rec) << 16) | sub.U16(rec + 2);
            if (pair == key)
                return sub.I16(rec + 4) / unitsPerEm;
            if (pair < key)
                lo = mid + 1;
            else
                hi = mid - 1;
        }
        return 0f;
    }

    /// <summary>Checks the pair count fits the subtable size.</summary>
    private static void ValidateFormat0(SfntReader.Slice sub)
    {
        sub.Require(0, 14);
        int nPairs = sub.U16(6);
        long need = 14L + (long)nPairs * 6;
        if (need > sub.Length)
            throw new FormatException("kern: truncated format 0 subtable");
    }
}
