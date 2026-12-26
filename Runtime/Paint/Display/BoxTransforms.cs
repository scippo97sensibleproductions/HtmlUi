#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Computes world matrices for boxes: parent matrix times the element's own transform list,
/// with scroll of ancestors applied. Sizes are sanitised so bad content never yields NaN.
/// </summary>
internal static class BoxTransforms
{
    /// <summary>Maximum nesting depth during walks; mirrors the DOM depth limit.</summary>
    public const int MaxDepth = 512;

    /// <summary>Sanitises a CSS length, returning 0 for NaN or infinity.</summary>
    public static float Clean(float v) => float.IsFinite(v) ? v : 0f;

    /// <summary>Sanitises a size, clamping negatives to 0 and huge values to a finite cap.</summary>
    public static float CleanSize(float v)
    {
        if (!float.IsFinite(v)) return 0f;
        if (v < 0f) return 0f;
        if (v > 1e6f) return 1e6f;
        return v;
    }

    /// <summary>Opacity after cleaning, so damaged values never reach a vertex.</summary>
    public static float CleanOpacity(float v)
    {
        if (!float.IsFinite(v)) return float.IsNaN(v) ? 1f : 0f;
        return Math.Clamp(v, 0f, 1f);
    }

    /// <summary>
    /// Element-local matrix: translate(origin) * translate * rotate * scale * transform list
    /// * translate(-origin), where origin is on the border box and percentages use it.
    /// </summary>
    public static Affine2D ElementMatrix(LayoutBox box, ComputedStyle style)
    {
        float w = CleanSize(box.Width);
        float h = CleanSize(box.Height);
        float ox = style.TransformOriginX.Resolve(w, w * 0.5f);
        float oy = style.TransformOriginY.Resolve(h, h * 0.5f);
        if (!float.IsFinite(ox)) ox = w * 0.5f;
        if (!float.IsFinite(oy)) oy = h * 0.5f;
        float originX = ox;
        float originY = oy;

        Affine2D m = Affine2D.Translate(originX, originY);
        float tx = style.TranslateX.Resolve(w, 0f);
        float ty = style.TranslateY.Resolve(h, 0f);
        m = m.Multiply(Affine2D.Translate(Clean(tx), Clean(ty)));
        float rot = Clean(style.Rotate);
        if (rot != 0f) m = m.Multiply(Affine2D.RotateDegrees(rot));
        float sx = Clean(style.ScaleX);
        float sy = Clean(style.ScaleY);
        if (sx != 1f || sy != 1f) m = m.Multiply(Affine2D.Scale(sx, sy));

        if (style.Transform is { Length: > 0 })
        {
            foreach (var fn in style.Transform)
            {
                Affine2D matrix = fn.ToMatrix(w, h);
                if (matrix.IsFinite) m = m.Multiply(matrix);
            }
        }

        m = m.Multiply(Affine2D.Translate(-originX, -originY));
        if (!m.IsFinite) return Affine2D.Identity;
        return m;
    }

    /// <summary>Whether the box is clipped by overflow on either axis (children get a clip).</summary>
    public static bool ClipsChildren(ComputedStyle style) =>
        style.OverflowX != Overflow.Visible || style.OverflowY != Overflow.Visible;
}
