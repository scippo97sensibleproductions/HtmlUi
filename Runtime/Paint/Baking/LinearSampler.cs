#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>Linear sampler: projects the point onto the CSS gradient line through the box centre.</summary>
internal sealed class LinearSampler : GradientSampler
{
    private readonly float cx, cy, dx, dy, length, invLength;

    /// <summary>Gradient line through the centre; a corner keyword aims the line at that corner.</summary>
    public LinearSampler(float w, float h, float angleDeg, GradientCorner corner)
    {
        float a = corner != GradientCorner.None ? CornerAngle(corner, w, h) : angleDeg;
        float rad = a * MathF.PI / 180f;
        if (corner == GradientCorner.None && angleDeg % 90f == 0f) OnlyAxis = angleDeg % 180f != 0f ? GradientAxis.Horizontal : GradientAxis.Vertical;
        dx = MathF.Sin(rad);
        dy = -MathF.Cos(rad);
        cx = w / 2f; cy = h / 2f;
        length = MathF.Abs(w * MathF.Sin(rad)) + MathF.Abs(h * MathF.Cos(rad));
        invLength = length > 0f ? 1f / length : 0f;
    }

    /// <summary>The axis colours can vary along, when the gradient is axis-aligned.</summary>
    public override GradientAxis? OnlyAxis { get; }

    /// <summary>Gradient line length in device px (the 0..1 span).</summary>
    public override float Length => length;

    /// <summary>Projection onto the gradient line, 0 at the start edge and 1 at the end.</summary>
    public override float Sample(float x, float y)
    {
        if (length <= 0f) return float.NaN;
        return ((x - cx) * dx + (y - cy) * dy) * invLength + 0.5f;
    }

    public override float PixelsPerUnitAt(float x, float y) => length;

    /// <summary>Step in gradient coordinate per device px along x, for the baker's row walk.</summary>
    public float StepPerPixelX => dx * invLength;

    /// <summary>Gradient coordinate at the left edge of a row at height y.</summary>
    public float RowStart(float y) => (-cx * dx + (y - cy) * dy) * invLength + 0.5f;
}
