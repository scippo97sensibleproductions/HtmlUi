#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Places the items of a line across it by auto margins or align-items.</summary>
internal static class CrossAxisPlacement
{
    /// <summary>Distance from the line's cross start to the baseline its baseline-aligned items share; 0 without any.</summary>
    public static float SharedBaseline(FlexLine line)
    {
        float shared = 0f;
        foreach (var item in line.Items)
            if (item.SharesBaseline) shared = Math.Max(shared, item.CrossMargins.Start + item.Baseline);
        return shared;
    }

    /// <summary>Cross size that fills the line; the caller limits it by the item's own minimum and maximum.</summary>
    public static float StretchedSize(FlexItem item, FlexLine line) => Math.Max(0f, line.Cross - item.CrossMargins.Sum);

    /// <summary>Sets CrossPosition and the auto parts of CrossMargins; Cross is final.</summary>
    public static void Place(FlexLine line)
    {
        float shared = SharedBaseline(line);
        foreach (var item in line.Items)
        {
            float free = line.Cross - item.OuterCross;
            if (item.CrossMargins.AutoCount > 0)
            {
                item.CrossMargins = item.CrossMargins.WithAuto(Math.Max(0f, free) / item.CrossMargins.AutoCount);
                item.CrossPosition = item.CrossMargins.Start;
                continue;
            }
            item.CrossPosition = item.CrossMargins.Start + item.Align switch
            {
                Align.End => free,
                Align.Center => free / 2f,
                Align.Baseline => shared - item.CrossMargins.Start - item.Baseline,
                _ => 0f,
            };
        }
    }
}
