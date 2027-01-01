#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>
/// The style of one element or pseudo-element as it looks right now. Without animations it equals the cascaded
/// style; otherwise the running animations are written over a copy of it.
/// </summary>
internal sealed class AnimatedStyle
{
    private readonly List<AnimationRun> animations = [];
    private readonly List<TransitionRun> transitions = [];
    private readonly List<LonghandHandler> moving = [];
    private ComputedStyle? cascaded;
    private ComputedStyle? frame;
    private double lastTime;
    private bool wasRendered;

    /// <summary>The style other layers read, or null; the same object for as long as there is a style.</summary>
    public ComputedStyle? Current { get; private set; }

    /// <summary>Grows whenever a value changes, which tells children that inherit from it.</summary>
    public int Version { get; private set; }

    /// <summary>Grows only when an inherited value (or a custom property) changes, so paint-only parent changes keep children's cached styles.</summary>
    public int InheritedVersion { get; private set; }

    /// <summary>True when the style can change by time alone.</summary>
    public bool IsRunning => transitions.Count > 0 || animations.Exists(static a => a.IsRunning);

    /// <summary>Every property a running animation or transition touches, once each.</summary>
    public IReadOnlyList<LonghandHandler> Moving => moving;

    /// <summary>End events of finished runs, waiting to be sent to the element: (type, property or animation name).</summary>
    public List<(string Type, string Detail)> PendingEndEvents { get; } = [];

    /// <summary>Sends the collected end events to the element and forgets them.</summary>
    public void DispatchEndEvents(Element element)
    {
        foreach (var (type, detail) in PendingEndEvents)
        {
            element.DispatchEvent(new UiEvent(type)
            {
                PropertyName = type == "transitionend" ? detail : null,
                AnimationName = type == "animationend" ? detail : null,
            });
        }
        PendingEndEvents.Clear();
    }

    /// <summary>Collects the end of every animation whose latest advance ended it.</summary>
    private void CollectFinishedAnimations()
    {
        foreach (var animation in animations)
            if (animation.JustFinished) PendingEndEvents.Add(("animationend", animation.Name));
    }

    /// <summary>Collects the end of every transition that is finished and not yet reported.</summary>
    private void CollectFinishedTransitions()
    {
        foreach (var transition in transitions)
        {
            if (!transition.IsFinished || transition.EndReported) continue;
            transition.EndReported = true;
            PendingEndEvents.Add(("transitionend", transition.Property.Name));
        }
    }

    /// <summary>Takes over a new cascaded style, or null when there is none any more, and returns what has to be redone.</summary>
    public DirtyKind Restyle(ComputedStyle? now, bool isRendered, double time, Func<AnimationSpec, KeyframeTrack[]> tracksOf)
    {
        Advance(time);
        CollectFinishedAnimations();
        if (now == null) return Remove();
        if (!isRendered || !wasRendered || Current == null || cascaded == null) Stop();
        else UpdateTransitions(cascaded, now, Current);
        if (isRendered) UpdateAnimations(now.Animations, tracksOf);
        wasRendered = isRendered;
        cascaded = now;

        CollectMoving();
        frame = moving.Count > 0 ? now.Clone() : null;
        if (frame != null) WriteRuns(frame);
        if (Current != null)
        {
            var changes = StyleUpdate.Apply(Current, frame ?? now, out bool isDifferent, out bool changedInherited);
            if (isDifferent) Version++;
            if (changedInherited) InheritedVersion++;
            return changes;
        }
        Version++;
        InheritedVersion++;
        Current = (frame ?? now).Clone();
        return DirtyKind.Structure;
    }

    /// <summary>Lets time pass and returns what has to be redone. It allocates nothing while no value changes.</summary>
    public DirtyKind Tick(double time, out bool changedInherited)
    {
        changedInherited = false;
        if (!Advance(time) || cascaded == null || frame == null || Current == null) return DirtyKind.None;
        foreach (var property in moving) property.Copy(cascaded, frame);
        CollectFinishedTransitions();
        CollectFinishedAnimations();
        transitions.RemoveAll(static t => t.IsFinished);
        WriteRuns(frame);

        var changes = DirtyKind.None;
        bool hadTransform = Current.HasTransform;
        foreach (var property in moving)
        {
            if (property.AreEqual(Current, frame)) continue;
            property.Copy(frame, Current);
            changes |= property.Affects;
            changedInherited |= property.Inherited;
        }
        if (Current.HasTransform != hadTransform) changes |= StyleUpdate.TransformAppeared;
        if (changes != DirtyKind.None) Version++;
        if (changedInherited) InheritedVersion++;
        return changes;
    }

    /// <summary>Moves every run forward by the time since the last call; non-finite times are ignored.</summary>
    private bool Advance(double time)
    {
        double seconds = double.IsFinite(time) ? Math.Max(time - lastTime, 0) : 0;
        if (double.IsFinite(time)) lastTime = time;
        bool changed = false;
        foreach (var animation in animations) changed |= animation.Advance(seconds);
        foreach (var transition in transitions) changed |= transition.Advance(seconds);
        return changed;
    }

    /// <summary>A changed value starts from what is visible now, so turning back halfway does not jump.</summary>
    private void UpdateTransitions(ComputedStyle before, ComputedStyle now, ComputedStyle current)
    {
        CollectFinishedTransitions();
        transitions.RemoveAll(t => t.IsFinished || !t.LeadsTo(now));
        if (now.Transitions.Length == 0)
        {
            transitions.Clear();
            return;
        }
        ComputedStyle? visible = null;
        foreach (var property in PropertyTable.Longhands)
        {
            if (property.AreEqual(before, now) || TransitionRules.Find(now.Transitions, property) is not { } spec) continue;
            transitions.Add(new TransitionRun(property, spec, visible ??= current.Clone(), now));
        }
        foreach (var transition in transitions) transition.Advance(0);
    }

    /// <summary>An animation that keeps its name goes on; one that is new starts from the beginning.</summary>
    private void UpdateAnimations(ImmutableArray<AnimationSpec> specs, Func<AnimationSpec, KeyframeTrack[]> tracksOf)
    {
        if (specs.Length == 0)
        {
            animations.Clear();
            return;
        }
        var old = animations.ToList();
        animations.Clear();
        foreach (var spec in specs)
        {
            var run = old.Find(a => a.Name == spec.Name) ?? new AnimationRun(spec);
            old.Remove(run);
            run.Use(spec, tracksOf(spec));
            run.Advance(0);
            animations.Add(run);
        }
    }

    /// <summary>Every property any running animation or transition touches, once each.</summary>
    private void CollectMoving()
    {
        moving.Clear();
        foreach (var animation in animations)
            foreach (var track in animation.Tracks)
                if (!moving.Contains(track.Property)) moving.Add(track.Property);
        foreach (var transition in transitions)
            if (!moving.Contains(transition.Property)) moving.Add(transition.Property);
    }

    /// <summary>Writes transitions first, then animations: in the cascade animations win over transitions.</summary>
    private void WriteRuns(ComputedStyle target)
    {
        foreach (var transition in transitions) transition.Write(target);
        foreach (var animation in animations) animation.Write(target);
    }

    /// <summary>Ends all animations and transitions at once (the element left or re-entered rendering).</summary>
    private void Stop()
    {
        animations.Clear();
        transitions.Clear();
    }

    /// <summary>Forgets the style entirely; structure must be redone when one existed.</summary>
    private DirtyKind Remove()
    {
        bool existed = Current != null;
        Stop();
        (Current, cascaded, frame) = (null, null, null);
        wasRendered = false;
        moving.Clear();
        PendingEndEvents.Clear();
        Version++;
        InheritedVersion++;
        return existed ? DirtyKind.Structure : DirtyKind.None;
    }
}
