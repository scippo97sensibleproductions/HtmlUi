#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Box shadows. Sigma is half the CSS blur radius. Outer shadows sit behind the border box with
/// the element cut out via the shader hole fields; the shader takes the spread off the radii again to
/// get those of the element. Inset shadows sit inside the padding box; the shader takes the spread off its radii for the hole.
/// </summary>
internal static class ShadowPainter
{
    /// <summary>Paints outer shadows (inset == false) in reverse list order.</summary>
    public static void PaintOuter(QuadEmitter emit, in PaintStep step)
    {
        var (box, _, world, opacity, _, _) = step;
        var shadows = box.Style.BoxShadows;
        if (shadows.Length == 0) return;
        float w = BoxTransforms.CleanSize(box.Width);
        float h = BoxTransforms.CleanSize(box.Height);
        if (w <= 0f || h <= 0f) return;
        var radii = BoxGeometry.BorderRadii(box);
        for (int i = shadows.Length - 1; i >= 0; i--)
        {
            var sh = shadows[i];
            if (sh is null || sh.Inset) continue;
            PaintOuterOne(emit, step, radii, w, h, sh, world, opacity);
        }
    }

    private static void PaintOuterOne(QuadEmitter emit, in PaintStep step, Corners<float> radii, float w, float h,
        Shadow sh, Affine2D world, float opacity)
    {
        var color = BoxGeometry.WithOpacity(sh.Color, opacity);
        if (color.A <= 0f) return;
        float ox = BoxTransforms.Clean(sh.OffsetX);
        float oy = BoxTransforms.Clean(sh.OffsetY);
        float sigma = SigmaOf(sh);
        float spread = BoxTransforms.Clean(sh.Spread);
        float sw = w + 2f * spread;
        float sh2 = h + 2f * spread;
        if (sw <= 0f || sh2 <= 0f) return;
        var shape = new QuadShape
        {
            X = ox - spread,
            Y = oy - spread,
            W = sw,
            H = sh2,
            BoxCx = w * 0.5f + ox,
            BoxCy = h * 0.5f + oy,
            BoxHx = sw * 0.5f,
            BoxHy = sh2 * 0.5f,
            Radii = GrowRadii(radii, spread),
            Mode = PaintMode.OuterShadow,
            Color = color,
            Sigma = sigma,
            Texture = TextureRef.None,
            Inner = new Edges<float>(-ox, -oy, w * 0.5f, h * 0.5f),
            U1 = 1f, V1 = 1f,
        };
        emit.Emit(shape, step);
    }

    /// <summary>Paints inset shadows in reverse list order, relative to the padding box.</summary>
    public static void PaintInset(QuadEmitter emit, in PaintStep step)
    {
        var (box, _, world, opacity, _, _) = step;
        var shadows = box.Style.BoxShadows;
        if (shadows.Length == 0) return;
        var e = box.Border;
        var (pw, ph) = BoxGeometry.PaddingSize(box);
        if (pw <= 0f || ph <= 0f) return;
        var inner = BoxGeometry.InnerRadii(box, BoxGeometry.BorderRadii(box));
        for (int i = shadows.Length - 1; i >= 0; i--)
        {
            var sh = shadows[i];
            if (sh is null || !sh.Inset) continue;
            PaintInsetOne(emit, step, e, pw, ph, inner, sh, world, opacity);
        }
    }

    private static void PaintInsetOne(QuadEmitter emit, in PaintStep step, Edges<float> e, float pw, float ph,
        Corners<float> inner, Shadow sh, Affine2D world, float opacity)
    {
        var color = BoxGeometry.WithOpacity(sh.Color, opacity);
        if (color.A <= 0f) return;
        float ox = BoxTransforms.Clean(sh.OffsetX);
        float oy = BoxTransforms.Clean(sh.OffsetY);
        float spread = BoxTransforms.Clean(sh.Spread);
        float quadCx = e.Left + pw * 0.5f;
        float quadCy = e.Top + ph * 0.5f;
        float innerHx = Math.Max(pw * 0.5f - spread, 0f);
        float innerHy = Math.Max(ph * 0.5f - spread, 0f);
        var shape = new QuadShape
        {
            X = e.Left,
            Y = e.Top,
            W = pw,
            H = ph,
            BoxCx = quadCx,
            BoxCy = quadCy,
            BoxHx = pw * 0.5f,
            BoxHy = ph * 0.5f,
            Radii = inner,
            Mode = PaintMode.InsetShadow,
            Color = color,
            Sigma = SigmaOf(sh),
            Texture = TextureRef.None,
            Inner = new Edges<float>(ox, oy, innerHx, innerHy),
            U1 = 1f, V1 = 1f,
        };
        emit.Emit(shape, step);
    }

    private static float SigmaOf(Shadow sh) => Math.Max(BoxTransforms.Clean(sh.Blur), 0f) * 0.5f;

    /// <summary>
    /// Spread grows a corner radius only when that radius is positive; a sharp corner stays sharp.
    /// Negative spread shrinks a positive radius, but never below zero.
    /// </summary>
    private static Corners<float> GrowRadii(Corners<float> r, float spread) => new(
        GrowOne(r.TopLeft, spread), GrowOne(r.TopRight, spread),
        GrowOne(r.BottomRight, spread), GrowOne(r.BottomLeft, spread));

    /// <summary>One corner after spread: sharp stays sharp, positive never goes negative.</summary>
    private static float GrowOne(float radius, float spread) =>
        radius <= 0f ? 0f : Math.Max(radius + spread, 0f);
}
