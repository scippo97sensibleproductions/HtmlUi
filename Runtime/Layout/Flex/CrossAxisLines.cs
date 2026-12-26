#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Sizes lines across the container and stacks them by align-content.</summary>
internal static class CrossAxisLines
{
    /// <summary>Sets Cross and CrossPosition of the lines and returns the cross size of the content; a NaN crossSize is unknown.</summary>
    public static float Arrange(List<FlexLine> lines, float crossSize, float gap, Align alignContent, bool isSingleLine)
    {
        bool isDefinite = !float.IsNaN(crossSize);
        if (lines.Count == 0) return isDefinite ? crossSize : 0f;
        if (isSingleLine && isDefinite)
        {
            lines[0].Cross = crossSize;
            return crossSize;
        }
        float total = gap * (lines.Count - 1);
        foreach (var line in lines) total += line.Cross = NaturalSize(line);
        float free = isDefinite ? crossSize - total : 0f;
        if (alignContent is Align.Normal or Align.Stretch && free > 0f)
            foreach (var line in lines) line.Cross += free / lines.Count;

        var space = SpaceDistribution.Of(alignContent, free, lines.Count);
        float pen = space.Start;
        foreach (var line in lines)
        {
            line.CrossPosition = pen;
            pen += line.Cross + gap + space.Between;
        }
        return isDefinite ? crossSize : total;
    }

    /// <summary>Room for the largest item, and for the baseline-aligned ones after they moved to their common baseline.</summary>
    private static float NaturalSize(FlexLine line)
    {
        float shared = CrossAxisPlacement.SharedBaseline(line), size = 0f;
        foreach (var item in line.Items)
            size = Math.Max(size, item.SharesBaseline ? shared - item.Baseline + item.Cross + item.CrossMargins.End : item.OuterCross);
        return size;
    }
}
