#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Selects which GPOS lookups belong to the kern feature.</summary>
internal static class GposKernLookups
{
    /// <summary>Returns the lookup list slice and sorted kern lookup indices using latn, else DFLT.</summary>
    internal static bool TrySelect(SfntReader.Slice gpos, out SfntReader.Slice lookupList, out int[] indices)
    {
        lookupList = default;
        indices = [];
        gpos.Require(0, 10);
        int scriptListOff = gpos.U16(4);
        int featureListOff = gpos.U16(6);
        int lookupListOff = gpos.U16(8);
        if (scriptListOff == 0 || featureListOff == 0 || lookupListOff == 0)
            return false;
        SfntReader.Slice scriptList = gpos.Sub(scriptListOff, gpos.Length - scriptListOff, "GPOS");
        SfntReader.Slice featureList = gpos.Sub(featureListOff, gpos.Length - featureListOff, "GPOS");
        lookupList = gpos.Sub(lookupListOff, gpos.Length - lookupListOff, "GPOS");
        int[] kernFeatures = KernFeatureIndices(featureList);
        if (kernFeatures.Length == 0)
            return false;
        indices = DefaultLangSysLookups(FindScript(scriptList, "latn"), featureList, kernFeatures);
        if (indices.Length == 0)
            indices = DefaultLangSysLookups(FindScript(scriptList, "DFLT"), featureList, kernFeatures);
        if (indices.Length == 0)
            return false;
        Array.Sort(indices);
        return true;
    }

    /// <summary>Feature-list indices whose tag is kern and whose table offset is non-zero.</summary>
    private static int[] KernFeatureIndices(SfntReader.Slice featureList)
    {
        var indices = new List<int>();
        int featureCount = featureList.U16(0);
        for (int i = 0; i < featureCount; i++)
        {
            int rec = 2 + i * 6;
            featureList.Require(rec, 6);
            if (featureList.Tag(rec) == "kern" && featureList.U16(rec + 4) != 0)
                indices.Add(i);
        }
        return [.. indices];
    }

    /// <summary>Script table slice for one tag, or null when absent or offset zero.</summary>
    private static SfntReader.Slice? FindScript(SfntReader.Slice scriptList, string tag)
    {
        int count = scriptList.U16(0);
        for (int i = 0; i < count; i++)
        {
            int rec = 2 + i * 6;
            scriptList.Require(rec, 6);
            if (scriptList.Tag(rec) != tag)
                continue;
            int off = scriptList.U16(rec + 4);
            if (off == 0)
                return null;
            return scriptList.Sub(off, scriptList.Length - off, "GPOS");
        }
        return null;
    }

    // Only the default language system applies; named language systems are ignored.
    private static int[] DefaultLangSysLookups(SfntReader.Slice? scriptTable, SfntReader.Slice featureList, int[] kernFeatures)
    {
        if (scriptTable is null)
            return [];
        SfntReader.Slice table = scriptTable.Value;
        table.Require(0, 2);
        int defaultOff = table.U16(0);
        if (defaultOff == 0)
            return [];
        SfntReader.Slice langSys = table.Sub(defaultOff, table.Length - defaultOff, "GPOS");
        var allowed = new HashSet<int>();
        langSys.Require(0, 6);
        int featureIndexCount = langSys.U16(4);
        for (int i = 0; i < featureIndexCount; i++)
        {
            langSys.Require(6 + i * 2, 2);
            allowed.Add(langSys.U16(6 + i * 2));
        }
        var indices = new List<int>();
        var seen = new HashSet<int>();
        foreach (int featureIndex in kernFeatures)
        {
            if (!allowed.Contains(featureIndex))
                continue;
            int rec = 2 + featureIndex * 6;
            int off = featureList.U16(rec + 4);
            SfntReader.Slice feature = featureList.Sub(off, featureList.Length - off, "GPOS");
            feature.Require(0, 4);
            int lookupCount = feature.U16(2);
            for (int i = 0; i < lookupCount; i++)
            {
                feature.Require(4 + i * 2, 2);
                int lookupIndex = feature.U16(4 + i * 2);
                if (seen.Add(lookupIndex))
                    indices.Add(lookupIndex);
            }
        }
        return [.. indices];
    }
}
