#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Where a keyframe animation is at a moment: iterations, direction, delay and fill mode.</summary>
internal static class AnimationTiming
{
    /// <summary>Progress from 0 to 1 through the keyframes; false while the animation has no effect.</summary>
    public static bool TryGetProgress(AnimationSpec spec, double elapsed, out float progress)
    {
        progress = 0f;
        double active = elapsed - spec.Delay, length = LengthOf(spec);
        double iteration, position;
        if (active < 0)
        {
            if (!spec.FillBackwards) return false;
            (iteration, position) = (0, 0);
        }
        else if (active >= length)
        {
            if (!spec.FillForwards) return false;
            (iteration, position) = EndOf(spec);
        }
        else
        {
            double iterations = active / spec.Duration;
            iteration = Math.Floor(iterations);
            position = iterations - iteration;
        }

        bool backwards = spec.Reverse != (spec.Alternate && iteration % 2 == 1);
        progress = (float)(backwards ? 1 - position : position);
        return true;
    }

    /// <summary>True once time no longer changes anything.</summary>
    public static bool IsFinished(AnimationSpec spec, double elapsed) => elapsed - spec.Delay >= LengthOf(spec);

    /// <summary>Total active seconds; a zero or negative duration/iteration count means finished at once.</summary>
    private static double LengthOf(AnimationSpec spec)
        => spec.Duration <= 0f || spec.Iterations <= 0f ? 0 : (double)spec.Duration * spec.Iterations;

    /// <summary>The last iteration is over at its end, not at the start of the one after it.</summary>
    private static (double Iteration, double Position) EndOf(AnimationSpec spec)
    {
        if (spec.Iterations <= 0f) return (0, 0);
        if (float.IsPositiveInfinity(spec.Iterations)) return (0, 1);
        double last = Math.Ceiling(spec.Iterations) - 1;
        return (last, spec.Iterations - last);
    }
}
