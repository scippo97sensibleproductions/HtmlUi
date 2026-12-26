#nullable enable
namespace HtmlUi.Text;

/// <summary>Evaluates one pair-adjustment lookup, stopping at the first covering subtable.</summary>
internal static class PairAdjustment
{
    /// <summary>Returns the XAdvance of the first covering subtable, or 0 when none covers the pair.</summary>
    internal static float EvaluateLookup(SfntReader.Slice lookupList, int lookupIndex, int left, int right, float unitsPerEm)
    {
        lookupList.Require(2 + lookupIndex * 2, 2);
        int lookupOff = lookupList.U16(2 + lookupIndex * 2);
        SfntReader.Slice lookup = lookupList.Sub(lookupOff, lookupList.Length - lookupOff, "GPOS");
        lookup.Require(0, 6);
        int lookupType = lookup.U16(0);
        int subtableCount = lookup.U16(4);
        for (int i = 0; i < subtableCount; i++)
        {
            lookup.Require(6 + i * 2, 2);
            int subOff = lookup.U16(6 + i * 2);
            SfntReader.Slice subtable = lookup.Sub(subOff, lookup.Length - subOff, "GPOS");
            (bool covered, float value) = EvaluateSubtable(lookupType, subtable, left, right, unitsPerEm);
            if (covered)
                return value;
        }
        return 0f;
    }

    /// <summary>PairPos (type 2) directly, or through an extension subtable (type 9).</summary>
    private static (bool Covered, float Value) EvaluateSubtable(int lookupType, SfntReader.Slice subtable, int left, int right, float unitsPerEm)
    {
        if (lookupType == 2)
            return EvaluatePairPos(subtable, left, right, unitsPerEm);
        if (lookupType == 9)
        {
            // Extension subtable: format, type of the real lookup, 32-bit offset to it.
            subtable.Require(0, 8);
            bool isKnown = subtable.U16(0) == 1;
            int extensionType = subtable.U16(2);
            uint extOff = subtable.U32(4);
            if (isKnown && extensionType == 2 && extOff != 0 && extOff < (uint)subtable.Length)
            {
                SfntReader.Slice inner = subtable.Sub((int)extOff, subtable.Length - (int)extOff, "GPOS");
                return EvaluatePairPos(inner, left, right, unitsPerEm);
            }
        }
        return (false, 0f);
    }

    /// <summary>Dispatches on the PairPos format (1: pair sets, 2: classes).</summary>
    private static (bool Covered, float Value) EvaluatePairPos(SfntReader.Slice subtable, int left, int right, float unitsPerEm)
    {
        subtable.Require(0, 8);
        int format = subtable.U16(0);
        if (format == 1)
            return EvaluateFormat1(subtable, left, right, unitsPerEm);
        if (format == 2)
            return EvaluateFormat2(subtable, left, right, unitsPerEm);
        return (false, 0f);
    }

    // Pair sets are sorted by second glyph, so lookup is a binary search.
    private static (bool Covered, float Value) EvaluateFormat1(SfntReader.Slice t, int left, int right, float unitsPerEm)
    {
        int coverageOff = t.U16(2);
        int valueFormat1 = t.U16(4);
        int valueFormat2 = t.U16(6);
        int size1 = ValueRecordSize(valueFormat1);
        int size2 = ValueRecordSize(valueFormat2);
        if (coverageOff == 0 || coverageOff >= t.Length)
            return (false, 0f);
        SfntReader.Slice coverage = t.Sub(coverageOff, t.Length - coverageOff, "GPOS");
        long leftIndex = OpenTypeLayout.CoverageIndex(coverage, left);
        if (leftIndex < 0)
            return (false, 0f);
        int pairSetCount = t.U16(8);
        if (leftIndex >= pairSetCount)
            return (false, 0f);
        t.Require(10 + (int)leftIndex * 2, 2);
        int pairSetOff = t.U16(10 + (int)leftIndex * 2);
        SfntReader.Slice pairSet = t.Sub(pairSetOff, t.Length - pairSetOff, "GPOS");
        int recordSize = 2 + size1 + size2;
        if (recordSize <= 0)
            return (false, 0f);
        int pairValueCount = pairSet.U16(0);
        int lo = 0;
        int hi = pairValueCount - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int rec = 2 + mid * recordSize;
            pairSet.Require(rec, 2);
            int secondGlyph = pairSet.U16(rec);
            if (secondGlyph == right)
            {
                float value = ReadXAdvance(pairSet, rec + 2, valueFormat1, unitsPerEm);
                return (true, value);
            }
            if (secondGlyph < right)
                lo = mid + 1;
            else
                hi = mid - 1;
        }
        return (false, 0f);
    }

    /// <summary>Class-based PairPos: class of each glyph indexes the record matrix.</summary>
    private static (bool Covered, float Value) EvaluateFormat2(SfntReader.Slice t, int left, int right, float unitsPerEm)
    {
        int coverageOff = t.U16(2);
        int valueFormat1 = t.U16(4);
        int valueFormat2 = t.U16(6);
        int classDef1Off = t.U16(8);
        int classDef2Off = t.U16(10);
        int class1Count = t.U16(12);
        int class2Count = t.U16(14);
        int size1 = ValueRecordSize(valueFormat1);
        int size2 = ValueRecordSize(valueFormat2);
        if (coverageOff == 0 || coverageOff >= t.Length)
            return (false, 0f);
        SfntReader.Slice coverage = t.Sub(coverageOff, t.Length - coverageOff, "GPOS");
        if (OpenTypeLayout.CoverageIndex(coverage, left) < 0)
            return (false, 0f);
        SfntReader.Slice classDef1 = t.Sub(classDef1Off, t.Length - classDef1Off, "GPOS");
        SfntReader.Slice classDef2 = t.Sub(classDef2Off, t.Length - classDef2Off, "GPOS");
        int class1 = OpenTypeLayout.ClassDefValue(classDef1, left);
        int class2 = OpenTypeLayout.ClassDefValue(classDef2, right);
        if (class1 < 0 || class1 >= class1Count || class2 < 0 || class2 >= class2Count)
            return (false, 0f);
        int recordSize = size1 + size2;
        if (recordSize <= 0)
            return (false, 0f);
        long recordPos = 16L + ((long)class1 * class2Count + class2) * recordSize;
        if (recordPos > t.Length) return (false, 0f);
        float value = ReadXAdvance(t, (int)recordPos, valueFormat1, unitsPerEm);
        return (true, value);
    }

    /// <summary>The XAdvance field of a value record, or 0 when the format has none.</summary>
    private static float ReadXAdvance(SfntReader.Slice slice, int rel, int valueFormat, float unitsPerEm)
    {
        // Without the XAdvance bit (4) there is no advance field to read.
        if ((valueFormat & 0x0004) == 0)
            return 0f;
        int pos = rel + XAdvanceOffset(valueFormat);
        slice.Require(pos, 2);
        return slice.I16(pos) / unitsPerEm;
    }

    /// <summary>Byte offset of XAdvance inside a value record.</summary>
    private static int XAdvanceOffset(int valueFormat)
    {
        // ValueFormat bits: XPlacement(1), YPlacement(2), XAdvance(4); XAdvance follows the first two fields.
        int offset = 0;
        if ((valueFormat & 0x0001) != 0) offset += 2;
        if ((valueFormat & 0x0002) != 0) offset += 2;
        return offset;
    }

    /// <summary>Record size in bytes: two per set bit of the value format.</summary>
    private static int ValueRecordSize(int valueFormat)
    {
        int size = 0;
        for (int bit = 0; bit < 12; bit++)
        {
            if ((valueFormat & (1 << bit)) != 0)
                size += 2;
        }
        return size;
    }
}
