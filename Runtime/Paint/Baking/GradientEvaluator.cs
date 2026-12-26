#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>One gradient ready to sample: its geometry, its stops, and where its hard edges are.</summary>
internal sealed class GradientEvaluator
{
    private readonly GradientSampler sampler;
    private readonly GradientStops stops;
    private readonly bool repeating;
    private readonly float span;
    private readonly float startPos;
    private readonly float invSpan;

    /// <summary>Precomputes the span and wrap inverse.</summary>
    private GradientEvaluator(GradientSampler sampler, GradientStops stops, bool repeating)
    {
        this.sampler = sampler;
        this.stops = stops;
        this.repeating = repeating;
        span = stops.Span;
        startPos = stops.Positions.Length > 0 ? stops.Positions[0] : 0f;
        invSpan = span > 0f ? 1f / span : 0f;
    }

    /// <summary>Builds the evaluator for one image over a device-size box; scale converts CSS px inside it.</summary>
    public static GradientEvaluator Create(GradientImage image, float w, float h, float scale)
    {
        var sampler = GradientSampler.For(image, w, h, scale);
        var stops = GradientStops.Build(image, sampler.Length, scale, image.Repeating, sampler.HasSeam);
        return new GradientEvaluator(sampler, stops, image.Repeating);
    }

    /// <summary>The sampler behind this evaluator, for the baker's row walk.</summary>
    public GradientSampler Sampler => sampler;

    /// <summary>Premultiplied colour at a device-space point.</summary>
    public (float R, float G, float B, float A) ColorAt(float x, float y) => Evaluate(Sample(x, y));

    /// <summary>Gradient coordinate at a device-space point.</summary>
    public float Sample(float x, float y) => sampler.Sample(x, y);

    /// <summary>Whether a hard edge lies within one device px of this gradient coordinate.</summary>
    public bool IsNearHardEdge(float t, float x, float y)
    {
        var edges = stops.HardEdgePositions;
        if (edges.Length == 0 || float.IsNaN(t)) return false;
        float pxPerUnit = sampler.PixelsPerUnitAt(x, y);
        if (!(pxPerUnit > 0f) || float.IsNaN(pxPerUnit)) return false;
        float tol = 1f / pxPerUnit;
        float tt = Wrap(t);
        foreach (float e in edges)
        {
            float d = tt - Wrap(e);
            if (d < 0f) d = -d;
            if (d <= tol) return true;
        }
        return false;
    }

    /// <summary>Folds a coordinate into the repeating period; identity when not repeating.</summary>
    private float Wrap(float t)
    {
        if (!repeating || span <= 0f) return t;
        float u = (t - startPos) * invSpan;
        return startPos + (u - MathF.Floor(u)) * span;
    }

    /// <summary>Premultiplied colour for a gradient coordinate, repeating or not.</summary>
    public (float R, float G, float B, float A) Evaluate(float t)
    {
        var colors = stops.Colors;
        var pos = stops.Positions;
        if (colors.Length == 0 || float.IsNaN(t)) return (0f, 0f, 0f, 0f);
        if (colors.Length == 1) return Premult(colors[0]);

        if (repeating && span <= 0f) return Premult(colors[^1]);
        float tt = Wrap(t);

        if (tt <= pos[0]) return Premult(colors[0]);
        if (tt >= pos[^1]) return Premult(colors[^1]);

        int i = 1;
        while (i < pos.Length && pos[i] < tt) i++;
        if (i >= pos.Length) return Premult(colors[^1]);
        float p0 = pos[i - 1], p1 = pos[i];
        if (p1 <= p0) return Premult(colors[i]);
        float f = (tt - p0) / (p1 - p0);
        var c0 = colors[i - 1]; var c1 = colors[i];
        float a = c0.A + (c1.A - c0.A) * f;
        float r = c0.R * c0.A + (c1.R * c1.A - c0.R * c0.A) * f;
        float g = c0.G * c0.A + (c1.G * c1.A - c0.G * c0.A) * f;
        float b = c0.B * c0.A + (c1.B * c1.A - c0.B * c0.A) * f;
        return (r, g, b, a);
    }

    /// <summary>Straight colour to premultiplied form.</summary>
    private static (float R, float G, float B, float A) Premult(Color4 c) =>
        (c.R * c.A, c.G * c.A, c.B * c.A, c.A);
}
