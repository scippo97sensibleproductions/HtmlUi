#nullable enable
namespace HtmlUi.Css;

/// <summary>
/// Shared alignment keyword for justify/align properties and flex item alignment.
/// <see cref="Auto"/> means "take the container's alignment"; <see cref="Normal"/> behaves as
/// <see cref="Stretch"/> for flex items and as start/end for content distribution.
/// </summary>
public enum Align
{
    /// <summary>Use the container's alignment (<c>align-self: auto</c>).</summary>
    Auto,

    /// <summary>The property's normal behaviour.</summary>
    Normal,

    /// <summary>Packed to the start.</summary>
    Start,

    /// <summary>Packed to the end.</summary>
    End,

    /// <summary>Centred.</summary>
    Center,

    /// <summary>Stretched to fill the line.</summary>
    Stretch,

    /// <summary>First baselines aligned.</summary>
    Baseline,

    /// <summary>Free space split between items, flush at both ends.</summary>
    SpaceBetween,

    /// <summary>Free space split around items.</summary>
    SpaceAround,

    /// <summary>Free space split evenly, ends included.</summary>
    SpaceEvenly,
}
