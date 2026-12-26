#nullable enable
namespace HtmlUi.Css;

/// <summary>One running CSS animation; iterations may be infinite.</summary>
public sealed record AnimationSpec
{
    /// <summary>Name of the @keyframes rule to play; empty or unknown names play nothing.</summary>
    public string Name { get; init; } = "";

    /// <summary>Seconds per run; 0 stops the animation immediately.</summary>
    public float Duration { get; init; }

    /// <summary>Seconds to wait before starting; negative starts partway through.</summary>
    public float Delay { get; init; }

    /// <summary>Pace within one run.</summary>
    public Easing Easing { get; init; } = Easing.Ease;

    /// <summary>How often the run repeats; <see cref="float.PositiveInfinity"/> never stops.</summary>
    public float Iterations { get; init; }

    /// <summary>Alternate direction each run instead of jumping back.</summary>
    public bool Alternate { get; init; }

    /// <summary>Play every run backwards.</summary>
    public bool Reverse { get; init; }

    /// <summary>Keep the last keyframe after the animation finishes.</summary>
    public bool FillForwards { get; init; }

    /// <summary>Show the first keyframe while waiting out the delay.</summary>
    public bool FillBackwards { get; init; }

    /// <summary>Hold the animation at its current position.</summary>
    public bool Paused { get; init; }
}
