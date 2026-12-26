#nullable enable
namespace HtmlUi.Text;

/// <summary>Sums GPOS kern adjustments over the selected lookups.</summary>
internal sealed class GposKerning
{
    private readonly SfntReader.Slice lookupList;
    private readonly int[] lookupIndices;
    private readonly float unitsPerEm;

    /// <summary>Holds the lookup list window and the selected kern lookups.</summary>
    private GposKerning(SfntReader.Slice lookupList, int[] lookupIndices, float unitsPerEm)
    {
        this.lookupList = lookupList;
        this.lookupIndices = lookupIndices;
        this.unitsPerEm = unitsPerEm;
    }

    /// <summary>Selects kern lookups from latn, else DFLT, keeping ascending index order.</summary>
    internal static GposKerning? Parse(SfntReader.Slice gpos, float unitsPerEm)
    {
        if (!GposKernLookups.TrySelect(gpos, out SfntReader.Slice lookupList, out int[] indices))
            return null;
        return new GposKerning(lookupList, indices, unitsPerEm);
    }

    /// <summary>Sums the XAdvance adjustments of every selected lookup for the pair.</summary>
    internal float Kerning(int left, int right)
    {
        int lookupCount = lookupList.U16(0);
        float total = 0f;
        foreach (int lookupIndex in lookupIndices)
        {
            if (lookupIndex < 0 || lookupIndex >= lookupCount)
                continue;
            total += PairAdjustment.EvaluateLookup(lookupList, lookupIndex, left, right, unitsPerEm);
        }
        return total;
    }
}
