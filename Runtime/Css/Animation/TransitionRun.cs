#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>One property on its way from an old value to a new one.</summary>
internal sealed class TransitionRun(LonghandHandler property, TransitionSpec spec, ComputedStyle from, ComputedStyle to)
{
    private double elapsed;
    private float position = float.NaN;

    /// <summary>The property being transitioned.</summary>
    public LonghandHandler Property => property;

    /// <summary>True once delay + duration have passed.</summary>
    public bool IsFinished => elapsed >= spec.Delay + spec.Duration;

    /// <summary>True once its end event has been collected.</summary>
    public bool EndReported { get; set; }

    /// <summary>True while the transition still leads to the value in the style.</summary>
    public bool LeadsTo(ComputedStyle style) => property.AreEqual(to, style);

    /// <summary>Lets time pass; true when the value changed.</summary>
    public bool Advance(double seconds)
    {
        elapsed += seconds;
        double progress = spec.Duration > 0f ? (elapsed - spec.Delay) / spec.Duration : elapsed >= spec.Delay ? 1 : 0;
        float eased = progress <= 0 ? 0f : spec.Easing.Evaluate((float)Math.Min(progress, 1));
        if (eased == position) return false;
        position = eased;
        return true;
    }

    /// <summary>Writes the blended value at the current eased position into the animated style.</summary>
    public void Write(ComputedStyle target) => property.Blend(from, to, position, target);
}
