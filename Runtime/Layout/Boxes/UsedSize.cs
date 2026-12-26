#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Decides the border-box size of a box from its style, natural size, aspect ratio and what the parent demands.</summary>
internal static class UsedSize
{
    /// <summary>Used width. The box's edges are resolved.</summary>
    public static float Width(LayoutBox box, in LayoutInput input, IBoxLayout boxes)
    {
        if (input.ForcedWidth is float forced)
            return Math.Max(BoxSizer.NonNegative(forced), box.EdgesX);

        if (BoxSizer.SpecifiedWidth(box, input.ContainingWidth) is float specified)
            return BoxSizer.ClampWidth(box, specified, input.ContainingWidth);

        if (ContentWidth(box, input, boxes) is float contentWidth)
            return contentWidth;

        if (WidthFromKnownHeight(box, input) is float ratioWidth)
            return ratioWidth;

        if (box.Replaced is ReplacedSize replaced)
            return ReplacedWidth(box, input, replaced);

        if (box.FieldWidth is float field)
            return BoxSizer.ClampWidth(box, field + box.EdgesX, input.ContainingWidth);

        if (input.WidthMode == WidthMode.Fill && !box.IsControl)
            return BoxSizer.ClampWidth(box, FillWidth(box, input), input.ContainingWidth);

        return ShrinkToFitWidth(box, input, boxes);
    }

    /// <summary>Used height, or null when the content decides. The width is final.</summary>
    public static float? Height(LayoutBox box, in LayoutInput input, float width)
    {
        if (input.ForcedHeight is float forced)
            return Math.Max(BoxSizer.NonNegative(forced), box.EdgesY);

        if (!input.IgnoreOwnHeight && BoxSizer.SpecifiedHeight(box, input.ContainingHeight) is float specified)
            return BoxSizer.ClampHeight(box, specified, input.ContainingHeight);

        if (SizeRatio.Of(box) is SizeRatio ratio)
        {
            float height = ratio.HeightFor(width);
            return input.IgnoreOwnHeight ? height : BoxSizer.ClampHeight(box, height, input.ContainingHeight);
        }

        if (box.Replaced is ReplacedSize replaced)
        {
            float height = BoxSizer.NonNegative(replaced.Height) + box.EdgesY;
            return input.IgnoreOwnHeight ? height : BoxSizer.ClampHeight(box, height, input.ContainingHeight);
        }

        return null;
    }

    /// <summary>Range of widths a parent sees when it sizes itself by its content.</summary>
    public static SizeRange Range(LayoutBox box, SizeRange content)
    {
        if (box.Style.Width.Percent == 0f && BoxSizer.SpecifiedWidth(box, 0f) is float specified)
        {
            float w = BoxSizer.ClampWidth(box, specified, float.NaN);
            return new SizeRange(w, w);
        }

        if (SizeRatio.Of(box) is SizeRatio ratio && BoxSizer.SpecifiedHeight(box, float.NaN) is float specifiedHeight)
        {
            float height = BoxSizer.ClampHeight(box, specifiedHeight, float.NaN);
            float w = BoxSizer.ClampWidth(box, ratio.WidthFor(height), float.NaN);
            return new SizeRange(w, w);
        }

        if (box.Style.Width.Kind == LengthKind.MinContent) content = new SizeRange(content.Min, content.Min);
        if (box.Style.Width.Kind == LengthKind.MaxContent) content = new SizeRange(content.Max, content.Max);
        float min = BoxSizer.ClampWidth(box, content.Min, float.NaN);
        float max = BoxSizer.ClampWidth(box, content.Max, float.NaN);
        if (box.Replaced.HasValue && (box.Style.Width.Percent != 0f || box.Style.MaxWidth.Percent != 0f))
            min = box.EdgesX;
        if (max < min) max = min;
        return new SizeRange(min, max);
    }

    /// <summary>The width for min-content, max-content and fit-content; null for any other style.</summary>
    private static float? ContentWidth(LayoutBox box, in LayoutInput input, IBoxLayout boxes) => box.Style.Width.Kind switch
    {
        LengthKind.MinContent => BoxSizer.ClampWidth(box, boxes.MeasureContent(box).Min, input.ContainingWidth),
        LengthKind.MaxContent => BoxSizer.ClampWidth(box, boxes.MeasureContent(box).Max, input.ContainingWidth),
        LengthKind.FitContent => ShrinkToFitWidth(box, input, boxes),
        _ => null,
    };

    /// <summary>Width implied by a known height through the aspect ratio; null when either is missing.</summary>
    private static float? WidthFromKnownHeight(LayoutBox box, in LayoutInput input)
    {
        float? height = KnownHeight(box, input);
        if (height is null || SizeRatio.Of(box) is not SizeRatio ratio)
            return null;
        return BoxSizer.ClampWidth(box, ratio.WidthFor(height.Value), input.ContainingWidth);
    }

    /// <summary>The height a parent or the style has already decided, border-box; null when undecided.</summary>
    private static float? KnownHeight(LayoutBox box, in LayoutInput input)
    {
        if (input.ForcedHeight is float forced)
            return Math.Max(BoxSizer.NonNegative(forced), box.EdgesY);
        if (!input.IgnoreOwnHeight && BoxSizer.SpecifiedHeight(box, input.ContainingHeight) is float specified)
            return BoxSizer.ClampHeight(box, specified, input.ContainingHeight);
        return null;
    }

    /// <summary>Natural width of a replaced box, backed off along its ratio when a height limit bites.</summary>
    private static float ReplacedWidth(LayoutBox box, in LayoutInput input, ReplacedSize replaced)
    {
        float width = BoxSizer.ClampWidth(box, BoxSizer.NonNegative(replaced.Width) + box.EdgesX, input.ContainingWidth);
        if (SizeRatio.Of(box) is SizeRatio ratio)
        {
            float height = ratio.HeightFor(width);
            float limited = input.IgnoreOwnHeight ? height : BoxSizer.ClampHeight(box, height, input.ContainingHeight);
            if (limited != height)
                width = BoxSizer.ClampWidth(box, ratio.WidthFor(limited), input.ContainingWidth);
        }
        return width;
    }

    /// <summary>Containing width minus the horizontal margins; the border box fills what is left.</summary>
    private static float FillWidth(LayoutBox box, in LayoutInput input)
        => input.ContainingWidth - box.Margin.Left - box.Margin.Right;

    /// <summary>Preferred width clamped into the available space, never below the min-content width.</summary>
    private static float ShrinkToFitWidth(LayoutBox box, in LayoutInput input, IBoxLayout boxes)
    {
        SizeRange range = boxes.MeasureContent(box);
        float space = input.AvailableWidth - box.Margin.Left - box.Margin.Right;
        float width = Math.Max(range.Min, Math.Min(space, range.Max));
        return BoxSizer.ClampWidth(box, width, input.ContainingWidth);
    }
}
