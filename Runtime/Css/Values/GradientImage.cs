#nullable enable
using System;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Base of the gradients: colour stops along a direction the kind defines. Paint bakes them to a texture.</summary>
public abstract record GradientImage : CssImage
{
    /// <summary>True for repeating gradients: the stop pattern tiles along the gradient line.</summary>
    public bool Repeating { get; init; }

    /// <summary>Colour stops in source order, with positions resolved against the box at paint time.</summary>
    public ImmutableArray<GradientStop> Stops { get; init; } = [];

    /// <summary>Compares the stops one by one, which the default for arrays does not.</summary>
    public virtual bool Equals(GradientImage? other)
        => base.Equals(other) && Repeating == other.Repeating && Stops.AsSpan().SequenceEqual(other.Stops.AsSpan());

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(EqualityContract);
        hash.Add(Repeating);
        foreach (GradientStop stop in Stops) hash.Add(stop);
        return hash.ToHashCode();
    }
}
