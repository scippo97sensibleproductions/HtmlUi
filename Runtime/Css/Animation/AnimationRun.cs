#nullable enable
namespace HtmlUi.Css;

/// <summary>One keyframe animation playing on one element.</summary>
internal sealed class AnimationRun(AnimationSpec spec)
{
    private double elapsed;

    /// <summary>Name of the @keyframes rule this run plays.</summary>
    public string Name => spec.Name;

    /// <summary>One track per animated property; replaced wholesale when the animation definition changes.</summary>
    public KeyframeTrack[] Tracks { get; private set; } = [];

    /// <summary>False while the animation waits or after it ended without a fill mode.</summary>
    public bool IsActive { get; private set; }

    private bool wasRunning;

    /// <summary>True only for the Advance call on which the animation stopped running by reaching its end.</summary>
    public bool JustFinished { get; private set; }

    /// <summary>True when time alone can still change something.</summary>
    public bool IsRunning => !spec.Paused && !AnimationTiming.IsFinished(spec, elapsed);

    /// <summary>Takes over changed settings and keyframes without starting again.</summary>
    public void Use(AnimationSpec newSpec, KeyframeTrack[] tracks) => (spec, Tracks) = (newSpec, tracks);

    /// <summary>Lets time pass; true when the animated values changed.</summary>
    public bool Advance(double seconds)
    {
        if (!spec.Paused) elapsed += seconds;
        bool running = IsRunning;
        JustFinished = wasRunning && !running && !spec.Paused;
        wasRunning = running;
        bool wasActive = IsActive;
        IsActive = AnimationTiming.TryGetProgress(spec, elapsed, out float progress);
        bool changed = IsActive != wasActive;
        if (!IsActive) return changed;
        foreach (var track in Tracks) changed |= track.MoveTo(progress);
        return changed;
    }

    /// <summary>Blends the current keyframe values into the animated style; nothing while inactive.</summary>
    public void Write(ComputedStyle target)
    {
        if (!IsActive) return;
        foreach (var track in Tracks) track.Write(target);
    }
}
