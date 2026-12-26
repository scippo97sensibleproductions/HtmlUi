#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// The box geometry every background layer shares: border-box size, border radii, and the padding
/// box the tiles are placed inside. One value so the painter, tile and baker stop passing the same
/// six numbers around separately.
/// </summary>
internal readonly record struct BackgroundArea(
    float Width, float Height, Corners<float> Radii,
    float PadX, float PadY, float PadWidth, float PadHeight)
{
    /// <summary>Border-box size from the layout box, radii resolved against it, and the padding box inside it.</summary>
    public static BackgroundArea Of(LayoutBox box)
    {
        float w = BoxTransforms.CleanSize(box.Width);
        float h = BoxTransforms.CleanSize(box.Height);
        var (padX, padY) = BoxGeometry.PaddingOrigin(box);
        var (padW, padH) = BoxGeometry.PaddingSize(box);
        return new BackgroundArea(w, h, BoxGeometry.BorderRadii(box), padX, padY, padW, padH);
    }

    /// <summary>True when images have no place; the colour still shows behind the borders.</summary>
    public bool HasNoPadding => !(PadWidth > 0f && PadHeight > 0f && float.IsFinite(PadWidth) && float.IsFinite(PadHeight));

    /// <summary>True when there is nothing to paint at all.</summary>
    public bool IsEmpty => Width <= 0f || Height <= 0f
        || !float.IsFinite(Width) || !float.IsFinite(Height);
}
