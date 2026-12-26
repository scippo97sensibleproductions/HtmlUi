#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Shared per-box geometry: border/padding/content origins, effective border widths and corner
/// radii. Painters query this instead of recomputing edges.
/// </summary>
internal static class BoxGeometry
{
    /// <summary>Padding origin relative to the border box.</summary>
    public static (float X, float Y) PaddingOrigin(LayoutBox box)
    {
        var e = box.Border;
        return (e.Left, e.Top);
    }

    /// <summary>Padding-box size.</summary>
    public static (float W, float H) PaddingSize(LayoutBox box)
    {
        var e = box.Border;
        float w = BoxTransforms.CleanSize(box.Width) - e.Left - e.Right;
        float h = BoxTransforms.CleanSize(box.Height) - e.Top - e.Bottom;
        return (MathF.Max(w, 0f), MathF.Max(h, 0f));
    }

    /// <summary>Content-box origin relative to the border box.</summary>
    public static (float X, float Y) ContentOrigin(LayoutBox box)
    {
        var e = box.Border;
        var p = box.Padding;
        return (e.Left + BoxTransforms.Clean(p.Left), e.Top + BoxTransforms.Clean(p.Top));
    }

    /// <summary>Content-box size.</summary>
    public static (float W, float H) ContentSize(LayoutBox box)
    {
        var (pw, ph) = PaddingSize(box);
        var p = box.Padding;
        float w = pw - BoxTransforms.Clean(p.Left) - BoxTransforms.Clean(p.Right);
        float h = ph - BoxTransforms.Clean(p.Top) - BoxTransforms.Clean(p.Bottom);
        return (MathF.Max(w, 0f), MathF.Max(h, 0f));
    }

    /// <summary>Inner (padding-box) corner radii: border radii minus the adjacent border widths.</summary>
    public static Corners<float> InnerRadii(LayoutBox box, Corners<float> outer)
    {
        var e = box.Border;
        float tl = MathF.Max(outer.TopLeft - MathF.Max(e.Top, e.Left), 0f);
        float tr = MathF.Max(outer.TopRight - MathF.Max(e.Top, e.Right), 0f);
        float br = MathF.Max(outer.BottomRight - MathF.Max(e.Bottom, e.Right), 0f);
        float bl = MathF.Max(outer.BottomLeft - MathF.Max(e.Bottom, e.Left), 0f);
        var (pw, ph) = PaddingSize(box);
        if (pw <= 0f || ph <= 0f) return new Corners<float>(0f);
        return ScaleRadii(new Corners<float>(tl, tr, br, bl), pw, ph);
    }

    /// <summary>Border-box corner radii resolved against the border box, scaled down on overlap.</summary>
    public static Corners<float> BorderRadii(LayoutBox box)
    {
        var r = box.Style.BorderRadius;
        float w = BoxTransforms.CleanSize(box.Width);
        float h = BoxTransforms.CleanSize(box.Height);
        float tl = BoxTransforms.Clean(r.TopLeft.Resolve(w, 0f));
        float tr = BoxTransforms.Clean(r.TopRight.Resolve(w, 0f));
        float br = BoxTransforms.Clean(r.BottomRight.Resolve(w, 0f));
        float bl = BoxTransforms.Clean(r.BottomLeft.Resolve(w, 0f));
        return ScaleRadii(new Corners<float>(tl, tr, br, bl), w, h);
    }

    /// <summary>Scales corner radii down when adjacent radii overlap an edge, per the CSS rule.</summary>
    public static Corners<float> ScaleRadii(Corners<float> radii, float w, float h)
    {
        float tl = BoxTransforms.CleanSize(radii.TopLeft);
        float tr = BoxTransforms.CleanSize(radii.TopRight);
        float br = BoxTransforms.CleanSize(radii.BottomRight);
        float bl = BoxTransforms.CleanSize(radii.BottomLeft);
        float top = tl + tr;
        float right = tr + br;
        float bottom = bl + br;
        float left = tl + bl;
        float f = 1f;
        if (top > w && top > 0f) f = Math.Min(f, w / top);
        if (right > h && right > 0f) f = Math.Min(f, h / right);
        if (bottom > w && bottom > 0f) f = Math.Min(f, w / bottom);
        if (left > h && left > 0f) f = Math.Min(f, h / left);
        if (f < 1f) { tl *= f; tr *= f; br *= f; bl *= f; }
        return new Corners<float>(tl, tr, br, bl);
    }

    /// <summary>Colour with opacity multiplied in; clamps so nothing non-finite reaches a vertex.</summary>
    public static Color4 WithOpacity(Color4 c, float opacity)
    {
        float a = c.A * opacity;
        if (!float.IsFinite(a)) a = 0f;
        a = Math.Clamp(a, 0f, 1f);
        float Channel(float v) => float.IsFinite(v) ? Math.Clamp(v, 0f, 1f) : 0f;
        return new Color4(Channel(c.R), Channel(c.G), Channel(c.B), a);
    }

    /// <summary>Whether any border side paints.</summary>
    public static bool HasBorder(LayoutBox box)
    {
        var e = box.Border;
        return e.Top > 0f || e.Right > 0f || e.Bottom > 0f || e.Left > 0f;
    }
}
