#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Where the nine slices of a border image are cut and where they go. Cuts are in units of the picture (its pixels, or
/// CSS px for a gradient), places in CSS px relative to the border box. Pure arithmetic; the painter draws it.
/// </summary>
internal readonly record struct BorderImageFrame(
    float Left, float Top, float Right, float Bottom, Edges<float> Widths, float PictureWidth, float PictureHeight, Edges<float> Slices)
{
    /// <summary>Applies outset, slice and width; sides that do not fit into the area get thinner by the same factor.</summary>
    public static BorderImageFrame Of(LayoutBox box, BorderImage image, (float Left, float Top, float Right, float Bottom) area, float pictureWidth, float pictureHeight)
    {
        float width = area.Right - area.Left, height = area.Bottom - area.Top;
        var slices = new Edges<float>(
            Cut(image.Slice.Top, pictureHeight), Cut(image.Slice.Right, pictureWidth),
            Cut(image.Slice.Bottom, pictureHeight), Cut(image.Slice.Left, pictureWidth));
        float top = Used(image.Width.Top, box.Border.Top, height, slices.Top), right = Used(image.Width.Right, box.Border.Right, width, slices.Right);
        float bottom = Used(image.Width.Bottom, box.Border.Bottom, height, slices.Bottom), left = Used(image.Width.Left, box.Border.Left, width, slices.Left);
        float fit = 1f;
        if (left + right > width) fit = width / (left + right);
        if (top + bottom > height) fit = MathF.Min(fit, height / (top + bottom));
        return new BorderImageFrame(area.Left, area.Top, area.Right, area.Bottom,
            new Edges<float>(top * fit, right * fit, bottom * fit, left * fit), pictureWidth, pictureHeight, slices);
    }

    /// <summary>The border box grown by the outset.</summary>
    public static (float Left, float Top, float Right, float Bottom) AreaOf(LayoutBox box, Edges<BorderImageLength> outset)
    {
        var border = box.Border;
        return (SliceRun.Snap(-Used(outset.Left, border.Left, 0f, 0f)), SliceRun.Snap(-Used(outset.Top, border.Top, 0f, 0f)),
            SliceRun.Snap(BoxTransforms.CleanSize(box.Width) + Used(outset.Right, border.Right, 0f, 0f)),
            SliceRun.Snap(BoxTransforms.CleanSize(box.Height) + Used(outset.Bottom, border.Bottom, 0f, 0f)));
    }

    /// <summary>Left, middle and right.</summary>
    public SliceAxis Columns(float texel) => Axis(Left, Right, Widths.Left, Widths.Right, PictureWidth, Slices.Left, Slices.Right, texel);

    /// <summary>Top, middle and bottom.</summary>
    public SliceAxis Rows(float texel) => Axis(Top, Bottom, Widths.Top, Widths.Bottom, PictureHeight, Slices.Top, Slices.Bottom, texel);

    /// <summary>How much larger than in the picture a side is drawn; 0 when it has no slice or no width.</summary>
    public static float Factor(float width, float slice) => width > 0f && slice > 0f ? width / slice : 0f;

    /// <summary>The middle is scaled like the top and the left side, else like the ones opposite, else not at all.</summary>
    public (float X, float Y) MiddleFactors
        => (FirstFactor(Factor(Widths.Top, Slices.Top), Factor(Widths.Bottom, Slices.Bottom)), FirstFactor(Factor(Widths.Left, Slices.Left), Factor(Widths.Right, Slices.Right)));

    private static float FirstFactor(float first, float second) => first > 0f ? first : second > 0f ? second : 1f;

    /// <summary>The lines between the slices lie on the same fine grid as every other corner, so neighbours share them exactly.</summary>
    private static SliceAxis Axis(float start, float end, float first, float last, float picture, float firstSlice, float lastSlice, float texel)
    {
        float from = SliceRun.Snap(start + first);
        float to = MathF.Max(from, SliceRun.Snap(end - last));
        return new SliceAxis(start, from, to, end, picture, firstSlice, lastSlice, MathF.Max(picture - firstSlice - lastSlice, 0f), texel);
    }

    private static float Cut(Length slice, float size) => Math.Clamp(BoxTransforms.Clean(slice.Resolve(size, 0f)), 0f, size);

    private static float Used(BorderImageLength length, float border, float basis, float slice) => BoxTransforms.CleanSize(length.Resolve(border, basis, slice));
}
