#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>An aspect ratio together with the edges it spans, so one border-box size converts to the other.</summary>
internal readonly record struct SizeRatio(float Value, float EdgesX, float EdgesY)
{
    /// <summary>
    /// The ratio of a box: its style aspect ratio when usable, else the natural ratio of a replaced box.
    /// A style ratio spans the border box under border-box sizing, the content box otherwise.
    /// </summary>
    internal static SizeRatio? Of(LayoutBox box)
    {
        float? aspect = box.Style.AspectRatio;
        if (aspect.HasValue && float.IsFinite(aspect.Value) && aspect.Value > 0f)
        {
            bool borderBox = box.Style.BoxSizing == BoxSizing.BorderBox;
            return new SizeRatio(aspect.Value, borderBox ? 0f : box.EdgesX, borderBox ? 0f : box.EdgesY);
        }
        if (box.Replaced is ReplacedSize replaced && replaced.HasRatio
            && float.IsFinite(replaced.Width) && float.IsFinite(replaced.Height)
            && replaced.Width > 0f && replaced.Height > 0f)
            return new SizeRatio(replaced.Width / replaced.Height, box.EdgesX, box.EdgesY);
        return null;
    }

    /// <summary>Border-box width belonging to a border-box height, kept finite.</summary>
    internal float WidthFor(float height) => BoxSizer.NonNegative(Math.Max(0f, height - EdgesY) * Value + EdgesX);

    /// <summary>Border-box height belonging to a border-box width, kept finite.</summary>
    internal float HeightFor(float width) => BoxSizer.NonNegative(Math.Max(0f, width - EdgesX) / Value + EdgesY);
}
