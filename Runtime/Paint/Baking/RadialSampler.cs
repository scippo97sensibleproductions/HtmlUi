#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>Radial sampler: distance from the centre, normalised so the farthest corner is at 1.</summary>
internal sealed class RadialSampler : GradientSampler
{
    private readonly float cx, cy, rx, ry, length;

    /// <summary>Ending shape ending at the farthest corner (circle) or side-ellipse.</summary>
    public RadialSampler(float w, float h, Length centerX, Length centerY, bool circle, float scale)
    {
        cx = ResolveCenter(centerX, w, scale, w / 2f);
        cy = ResolveCenter(centerY, h, scale, h / 2f);
        float dx = MathF.Max(cx, w - cx);
        float dy = MathF.Max(cy, h - cy);
        if (circle)
        {
            float r = MathF.Sqrt(dx * dx + dy * dy);
            rx = r; ry = r; length = r;
        }
        else
        {
            // Farthest-corner ellipse: the farthest corner lies on the ellipse, so each radius
            // grows by sqrt(2) over the farthest-side distance. Px stops measure along rx.
            rx = dx * MathF.Sqrt(2f);
            ry = dy * MathF.Sqrt(2f);
            length = rx;
        }
    }

    /// <summary>Horizontal radius in device px (the unit for px stops).</summary>
    public override float Length => length;

    /// <summary>Normalised elliptical distance from the centre.</summary>
    public override float Sample(float x, float y)
    {
        if (rx <= 0f || ry <= 0f || length <= 0f) return float.NaN;
        float nx = (x - cx) / rx;
        float ny = (y - cy) / ry;
        return MathF.Sqrt(nx * nx + ny * ny);
    }

    public override float PixelsPerUnitAt(float x, float y) => length;
}
