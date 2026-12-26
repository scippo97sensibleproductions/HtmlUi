#nullable enable
namespace HtmlUi.Css;

/// <summary>The style at one point of an animation and the curve towards the next point.</summary>
internal readonly record struct KeyframeStop(float Offset, ComputedStyle Style, Easing Easing);
