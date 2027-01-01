#nullable enable
using System;
using System.Numerics;

namespace HtmlUi.Paint;

/// <summary>Draws the filled shapes of an inline svg, scaled from its viewBox into the box.</summary>
internal static class SvgPainter
{
    /// <summary>True and painted when the step's box is an svg with shapes.</summary>
    public static bool TryPaint(QuadEmitter emit, in PaintStep step)
    {
        if (step.Box.Svg is not { } picture || picture.Shapes.Count == 0) return false;
        var box = step.Box;
        if (box.Width <= 0f || box.Height <= 0f) return true;
        float innerW = Math.Max(0f, box.Width - box.Border.Left - box.Border.Right - box.Padding.Left - box.Padding.Right);
        float innerH = Math.Max(0f, box.Height - box.Border.Top - box.Border.Bottom - box.Padding.Top - box.Padding.Bottom);
        float scaleX = picture.ViewW > 0f ? innerW / picture.ViewW : 1f;
        float scaleY = picture.ViewH > 0f ? innerH / picture.ViewH : 1f;
        float offsetX = box.Border.Left + box.Padding.Left;
        float offsetY = box.Border.Top + box.Padding.Top;
        var points = new Vector2[MaxPoints];
        emit.BeginShape();
        try
        {
            foreach (var (color, shape) in picture.Shapes)
            {
                var c = BoxGeometry.WithOpacity(color, step.Opacity);
                if (c.A <= 0f || shape.Length < 3) continue;
                int count = Math.Min(shape.Length, points.Length);
                for (int i = 0; i < count; i++)
                {
                    var (px, py) = shape[i];
                    points[i] = new Vector2(
                        offsetX + (px - picture.ViewX) * scaleX,
                        offsetY + (py - picture.ViewY) * scaleY);
                }
                var quad = new QuadShape
                {
                    X = 0f, Y = 0f, W = box.Width, H = box.Height,
                    Mode = PaintMode.Solid, Color = c,
                    Texture = TextureRef.None, U1 = 1f, V1 = 1f,
                };
                emit.EmitPolygon(points.AsSpan(0, count), quad, step);
            }
        }
        finally { emit.EndShape(); }
        return true;
    }

    private const int MaxPoints = 4096;
}
