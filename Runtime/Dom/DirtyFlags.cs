#nullable enable
namespace HtmlUi.Dom;

/// <summary>
/// Which pipeline stages must rerun after a change; higher bits include the lower work.
/// <see cref="Structure"/> reruns everything, <see cref="Style"/> restyles (and therefore repaints),
/// <see cref="Layout"/> relayouts and repaints, <see cref="Paint"/> only repaints. Animations of
/// transform, opacity, colour and background-position must never set more than <see cref="Paint"/>.
/// </summary>
[System.Flags]
public enum DirtyFlags
{
    /// <summary>Nothing changed.</summary>
    None = 0,

    /// <summary>Only the picture changed; layout and styles are still valid.</summary>
    Paint = 1,

    /// <summary>Sizes or positions may have moved, so layout and paint must rerun.</summary>
    Layout = 2,

    /// <summary>Styles may have changed, which can imply layout and paint.</summary>
    Style = 4,

    /// <summary>The tree itself changed; everything after it must rerun.</summary>
    Structure = 8,
}