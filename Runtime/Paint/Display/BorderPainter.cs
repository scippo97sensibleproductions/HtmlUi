#nullable enable
using System;
using System.Numerics;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Borders. Equal colours use one Border-mode quad; different colours use one Border-mode quad
/// per side (clipped to its mitred half by the polygon) so inner corners stay rounded and the
/// diagonal seams are anti-aliased by the shader ramp.
/// </summary>
internal static class BorderPainter
{
    /// <summary>The colour that all sides with a width share, or null when they differ. Runs for every border of every repaint, so it allocates nothing.</summary>
    private static Color4? RingColor(in Edges<float> widths, in Edges<Color4> colors)
    {
        var color = widths.Top > 0f ? colors.Top : widths.Right > 0f ? colors.Right : widths.Bottom > 0f ? colors.Bottom : colors.Left;
        bool isShared = (widths.Top <= 0f || colors.Top == color) && (widths.Right <= 0f || colors.Right == color)
            && (widths.Bottom <= 0f || colors.Bottom == color) && (widths.Left <= 0f || colors.Left == color);
        return isShared ? color : null;
    }

    /// <summary>Paints the border picture, or else the border ring (or mitred sides), and the outline outside it.</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step, PaintContext context)
    {
        var (box, _, world, opacity, _, _) = step;
        var style = box.Style;
        var e = box.Border;
        float w = BoxTransforms.CleanSize(box.Width);
        float h = BoxTransforms.CleanSize(box.Height);
        if (w <= 0f || h <= 0f) return;
        var radii = BoxGeometry.BorderRadii(box);
        if (!BorderImagePainter.TryPaint(emit, step, context) && BoxGeometry.HasBorder(box))
        {
            if (RingColor(e, style.BorderColor) is { } color) PaintRing(emit, step, color, opacity, e, w, h, radii);
            else PaintSides(emit, step, style, e, w, h, radii, opacity);
        }
        PaintOutline(emit, step, style, w, h, radii, opacity);
    }

    private static void PaintRing(QuadEmitter emit, in PaintStep step, Color4 color, float opacity,
        Edges<float> e, float w, float h, Corners<float> radii)
    {
        var c = BoxGeometry.WithOpacity(color, opacity);
        if (c.A <= 0f) return;
        var shape = new QuadShape
        {
            X = 0f, Y = 0f, W = w, H = h,
            Radii = radii, Mode = PaintMode.Border, Color = c,
            Texture = TextureRef.None, Inner = e, U1 = 1f, V1 = 1f,
        };
        emit.Emit(shape, step);
    }

    private static void PaintSides(QuadEmitter emit, in PaintStep step, ComputedStyle style, Edges<float> e,
        float w, float h, Corners<float> radii, float opacity)
    {
        float t = e.Top, r = e.Right, b = e.Bottom, l = e.Left;
        emit.BeginShape();
        PaintSide(emit, step, style.BorderColor.Top, opacity, w, h, radii, e,
            (0f, 0f), (w, 0f), (w - r, t), (l, t));
        PaintSide(emit, step, style.BorderColor.Right, opacity, w, h, radii, e,
            (w, 0f), (w, h), (w - r, h - b), (w - r, t));
        PaintSide(emit, step, style.BorderColor.Bottom, opacity, w, h, radii, e,
            (0f, h), (w, h), (w - r, h - b), (l, h - b));
        PaintSide(emit, step, style.BorderColor.Left, opacity, w, h, radii, e,
            (0f, 0f), (l, t), (l, h - b), (0f, h));
        emit.EndShape();
    }

    private static void PaintSide(QuadEmitter emit, in PaintStep step, Color4 color, float opacity,
        float w, float h, Corners<float> radii, Edges<float> inner,
        (float X, float Y) p0, (float X, float Y) p1, (float X, float Y) p2, (float X, float Y) p3)
    {
        var c = BoxGeometry.WithOpacity(color, opacity);
        if (c.A <= 0f) return;
        Span<Vector2> points = stackalloc Vector2[4];
        points[0] = new Vector2(p0.X, p0.Y);
        points[1] = new Vector2(p1.X, p1.Y);
        points[2] = new Vector2(p2.X, p2.Y);
        points[3] = new Vector2(p3.X, p3.Y);
        var shape = new QuadShape
        {
            X = 0f, Y = 0f, W = w, H = h,
            BoxCx = w * 0.5f, BoxCy = h * 0.5f, BoxHx = w * 0.5f, BoxHy = h * 0.5f,
            // Border mode subtracts the rounded inner padding box in the shader, so the inner
            // corners stay round; the polygon only clips this side's mitred half.
            Radii = radii, Mode = PaintMode.Border, Color = c,
            Texture = TextureRef.None, Inner = inner, U1 = 1f, V1 = 1f,
        };
        emit.EmitPolygon(points, shape, step);
    }

    private static void PaintOutline(QuadEmitter emit, in PaintStep step, ComputedStyle style,
        float w, float h, Corners<float> radii, float opacity)
    {
        float ow = BoxTransforms.Clean(style.OutlineWidth);
        if (ow <= 0f) return;
        float offset = BoxTransforms.Clean(style.OutlineOffset);
        float x = -offset - ow;
        float y = -offset - ow;
        float rw = w + 2f * (offset + ow);
        float rh = h + 2f * (offset + ow);
        if (rw <= 0f || rh <= 0f) return;
        // Negative offset may close the inner hole; the shader hole degenerates safely, so do not drop the outline.
        var c = BoxGeometry.WithOpacity(style.OutlineColor, opacity);
        if (c.A <= 0f) return;
        float grow = offset + ow;
        var outlineRadii = new Corners<float>(
            Math.Max(radii.TopLeft + grow, 0f), Math.Max(radii.TopRight + grow, 0f),
            Math.Max(radii.BottomRight + grow, 0f), Math.Max(radii.BottomLeft + grow, 0f));
        var shape = new QuadShape
        {
            X = x, Y = y, W = rw, H = rh,
            Radii = outlineRadii, Mode = PaintMode.Border, Color = c,
            Texture = TextureRef.None, Inner = new Edges<float>(ow), U1 = 1f, V1 = 1f,
        };
        emit.Emit(shape, step);
    }
}
