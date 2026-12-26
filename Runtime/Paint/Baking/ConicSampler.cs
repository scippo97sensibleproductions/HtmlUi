#nullable enable
using System.Linq;
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>Conic sampler: clockwise angle from twelve o'clock, in turns from the gradient start.</summary>
internal sealed class ConicSampler : GradientSampler
{
    private readonly float cx, cy, startTurns;

    /// <summary>Center in device px and start angle in turns.</summary>
    public ConicSampler(float w, float h, ConicGradient gradient, float scale)
    {
        cx = ResolveCenter(gradient.CenterX, w, scale, w / 2f);
        cy = ResolveCenter(gradient.CenterY, h, scale, h / 2f);
        startTurns = gradient.AngleDeg / 360f;
        HasSeam = !IsCheckerboard(gradient);
    }

    /// <summary>True unless this is a quarter-turn checkerboard, whose edges are axis-aligned.</summary>
    public override bool HasSeam { get; }

    // Gradient space for conic is one full turn, so percent stops divide by 1.
    public override float Length => 1f;

    /// <summary>Turns clockwise from twelve o'clock, relative to the start angle, in [0,1).</summary>
    public override float Sample(float x, float y)
    {
        float dx = x - cx, dy = y - cy;
        if (dx == 0f && dy == 0f) return 0f;
        float ang = MathF.Atan2(dx, -dy) * 180f / MathF.PI;
        float t = ang / 360f - startTurns;
        t -= MathF.Floor(t);
        return t;
    }

    // One turn spans the circumference at the distance from the centre; the pixel around the centre sees every colour.
    public override float PixelsPerUnitAt(float x, float y)
    {
        float dx = x - cx, dy = y - cy;
        return 2f * MathF.PI * MathF.Max(MathF.Sqrt(dx * dx + dy * dy), 0.5f);
    }

    /// <summary>True when all edges run along the sides of the box, as in a checkerboard. Those are sharp without smoothing.</summary>
    private static bool IsCheckerboard(ConicGradient gradient)
        => gradient.Repeating && gradient.AngleDeg % 90f == 0f && gradient.Stops.Length > 0 && gradient.Stops.All(IsAtQuarter);

    /// <summary>True when a stop sits on a quarter turn.</summary>
    private static bool IsAtQuarter(GradientStop stop)
    {
        if (stop.Position is not { Kind: LengthKind.Value } position || Math.Abs(position.Px) > 1e-6f) return false;
        float quarters = position.Percent / 25f;
        return Math.Abs(quarters - MathF.Round(quarters)) <= 1e-4f;
    }
}
