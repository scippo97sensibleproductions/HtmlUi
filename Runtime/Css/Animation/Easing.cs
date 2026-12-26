#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Timing curve; cubic-bezier is solved on x so progress stays monotonic and stable.</summary>
public sealed record Easing
{
    /// <summary>Which curve this is: linear, cubic-bezier or steps.</summary>
    public EasingKind Kind { get; init; }

    /// <summary>First bezier control point x (0..1).</summary>
    public float X1 { get; init; }

    /// <summary>First bezier control point y; may overshoot outside 0..1 for springy curves.</summary>
    public float Y1 { get; init; }

    /// <summary>Second bezier control point x (0..1).</summary>
    public float X2 { get; init; }

    /// <summary>Second bezier control point y; may overshoot.</summary>
    public float Y2 { get; init; }

    /// <summary>Number of steps for <see cref="EasingKind.Steps"/>.</summary>
    public int StepCount { get; init; }

    /// <summary>Steps jump at the start of each interval (<c>steps(…, start)</c>) instead of the end.</summary>
    public bool StepStart { get; init; }

    /// <summary>Constant pace.</summary>
    public static Easing Linear { get; } = new Easing { Kind = EasingKind.Linear };

    /// <summary>The CSS <c>ease</c> curve.</summary>
    public static Easing Ease { get; } = CubicBezier(0.25f, 0.1f, 0.25f, 1f);

    /// <summary>Slow start, fast end.</summary>
    public static Easing EaseIn { get; } = CubicBezier(0.42f, 0f, 1f, 1f);

    /// <summary>Fast start, slow end.</summary>
    public static Easing EaseOut { get; } = CubicBezier(0f, 0f, 0.58f, 1f);

    /// <summary>Slow at both ends.</summary>
    public static Easing EaseInOut { get; } = CubicBezier(0.42f, 0f, 0.58f, 1f);

    /// <summary>Creates a cubic-bezier timing curve.</summary>
    public static Easing CubicBezier(float x1, float y1, float x2, float y2)
    {
        return new Easing { Kind = EasingKind.CubicBezier, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2 };
    }

    /// <summary>Maps linear progress to eased progress, clamping the input to 0..1.</summary>
    public float Evaluate(float t)
    {
        if (t <= 0f) t = 0f;
        if (t >= 1f) t = 1f;
        switch (Kind)
        {
            case EasingKind.Linear:
                return t;
            case EasingKind.Steps:
                if (StepCount <= 0) return t;
                if (StepStart)
                {
                    float s = (float)Math.Floor(t * StepCount) / StepCount + 1f / StepCount;
                    return s > 1f ? 1f : s;
                }
                return (float)Math.Floor(t * StepCount) / StepCount;
            default:
                return EvaluateBezier(t);
        }
    }

    /// <summary>Solves the bezier for x = t (Newton with bisection fallback), then reads y.</summary>
    private float EvaluateBezier(float t)
    {
        float lo = 0f, hi = 1f, u = t;
        for (int i = 0; i < 16; i++)
        {
            float x = Sample(u, X1, X2);
            float err = x - t;
            if (Math.Abs(err) < 1e-6f) break;
            // The bracket closes around the point that was measured, before moving on to the next one.
            if (x < t) lo = u; else hi = u;
            float d = Derivative(u, X1, X2);
            if (Math.Abs(d) < 1e-6f)
            {
                u = (lo + hi) * 0.5f;
            }
            else
            {
                float next = u - err / d;
                if (next <= lo || next >= hi) next = (lo + hi) * 0.5f;
                u = next;
            }
        }
        return Sample(u, Y1, Y2);
    }

    /// <summary>One component of the cubic bezier at parameter u (endpoints pinned to 0 and 1).</summary>
    private static float Sample(float u, float p1, float p2)
    {
        float v = 1f - u;
        return 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u;
    }

    /// <summary>Derivative of <see cref="Sample"/> with respect to u.</summary>
    private static float Derivative(float u, float p1, float p2)
    {
        float v = 1f - u;
        return 3f * v * v * p1 + 6f * v * u * (p2 - p1) + 3f * u * u * (1f - p2);
    }
}
