#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Replaced content. One rule for every object-fit: compute the fitted rect, intersect it with the
/// content box, and derive the UVs from the intersection.
/// </summary>
internal static class ImagePainter
{
    /// <summary>Paints the image quad covering the part of the fitted rect inside the content box.</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step,
        string address, float naturalW, float naturalH)
    {
        var (box, _, world, opacity, _, _) = step;
        if (string.IsNullOrEmpty(address)) return;
        var (cx0, cy0) = BoxGeometry.ContentOrigin(box);
        var (cw, ch) = BoxGeometry.ContentSize(box);
        if (cw <= 0f || ch <= 0f) return;
        if (naturalW <= 0f || naturalH <= 0f || !float.IsFinite(naturalW) || !float.IsFinite(naturalH)) return;
        var (rect, u0, v0, u1, v1) = FitRect(box.Style.ObjectFit, cx0, cy0, cw, ch, naturalW, naturalH);
        if (rect.W <= 0f || rect.H <= 0f) return;
        var shape = new QuadShape
        {
            X = rect.X, Y = rect.Y, W = rect.W, H = rect.H,
            Mode = PaintMode.Texture,
            Color = BoxGeometry.WithOpacity(Color4.White, opacity),
            Texture = TextureRef.Image(address, box.Style.ImagePixelated, repeat: false),
            U0 = u0, V0 = v0, U1 = u1, V1 = v1,
        };
        emit.Emit(shape, step);
    }

    /// <summary>
    /// Fitted rect intersected with the content box, with matching source UVs.
    /// </summary>
    private static ((float X, float Y, float W, float H) Rect, float U0, float V0, float U1, float V1) FitRect(
        ObjectFit fit, float cx0, float cy0, float cw, float ch, float nw, float nh)
    {
        float iw, ih;
        switch (fit)
        {
            case ObjectFit.Contain:
                float sMin = Math.Min(cw / nw, ch / nh);
                iw = nw * sMin;
                ih = nh * sMin;
                break;
            case ObjectFit.Cover:
                float sMax = Math.Max(cw / nw, ch / nh);
                iw = nw * sMax;
                ih = nh * sMax;
                break;
            case ObjectFit.None:
                iw = nw;
                ih = nh;
                break;
            default:
                iw = cw;
                ih = ch;
                break;
        }
        float ox = cx0 + (cw - iw) * 0.5f;
        float oy = cy0 + (ch - ih) * 0.5f;
        float left = Math.Max(ox, cx0);
        float top = Math.Max(oy, cy0);
        float right = Math.Min(ox + iw, cx0 + cw);
        float bottom = Math.Min(oy + ih, cy0 + ch);
        float u0 = iw > 0f ? (left - ox) / iw : 0f;
        float u1 = iw > 0f ? (right - ox) / iw : 0f;
        float v0 = ih > 0f ? (top - oy) / ih : 0f;
        float v1 = ih > 0f ? (bottom - oy) / ih : 0f;
        return ((left, top, Math.Max(right - left, 0f), Math.Max(bottom - top, 0f)), u0, v0, u1, v1);
    }
}
