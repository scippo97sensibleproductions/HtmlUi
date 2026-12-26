#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>Adjoining vertical margins being collapsed: the largest positive plus the most negative one.</summary>
internal readonly record struct MarginStrut(float Positive, float Negative)
{
    /// <summary>The collapsed margin.</summary>
    public float Sum => Positive + Negative;

    /// <summary>A strut holding one margin.</summary>
    public static MarginStrut Of(float margin) => new(Math.Max(margin, 0f), Math.Min(margin, 0f));

    /// <summary>This strut with another set of margins adjoining it.</summary>
    public MarginStrut Join(MarginStrut other) =>
        new(Math.Max(Positive, other.Positive), Math.Min(Negative, other.Negative));
}
