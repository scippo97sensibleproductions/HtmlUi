#nullable enable
using System;
using HtmlUi.Engine;

namespace HtmlUi.Unity;

/// <summary>Turns a held navigation vector into one press plus delayed repeats, without any Unity types.</summary>
internal sealed class NavigationRepeat
{
    internal const float Threshold = 0.5f;
    internal const double DelaySeconds = 0.4;
    internal const double IntervalSeconds = 0.12;

    private bool held;
    private NavDirection direction;
    private double nextAt;

    /// <summary>Feeds one frame of navigation input; returns true when focus should move.</summary>
    public bool Poll(float x, float y, double deltaSeconds, out NavDirection result)
    {
        result = direction;
        NavDirection? current = DominantDirection(x, y);
        if (!current.HasValue)
        {
            held = false;
            return false;
        }
        if (!held || current.Value != direction)
        {
            held = true;
            direction = current.Value;
            result = current.Value;
            nextAt = DelaySeconds;
            return true;
        }
        double step = double.IsFinite(deltaSeconds) ? Math.Max(deltaSeconds, 0.0) : 0.0;
        nextAt -= step;
        if (nextAt > 0.0) return false;
        result = current.Value;
        // Keep sub-interval carry-over (tested); cap multi-interval debt so a long hitch
        // fires one step rather than a burst of catch-up steps on following frames.
        nextAt = IntervalSeconds + nextAt;
        if (nextAt < 0.0) nextAt = 0.0;
        return true;
    }

    /// <summary>Forgets the held direction, e.g. when input is disabled.</summary>
    public void Reset() => held = false;

    /// <summary>Stronger axis past the threshold wins; ties go horizontal; non-finite is null.</summary>
    internal static NavDirection? DominantDirection(float x, float y)
    {
        float ax = x < 0f ? -x : x;
        float ay = y < 0f ? -y : y;
        if (float.IsNaN(ax) || float.IsNaN(ay) || float.IsInfinity(ax) || float.IsInfinity(ay)) return null;
        if (ax < Threshold && ay < Threshold) return null;
        if (ax >= ay) return x > 0f ? NavDirection.Right : NavDirection.Left;
        return y > 0f ? NavDirection.Up : NavDirection.Down;
    }
}
