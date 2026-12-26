#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// Everything a parent learns from laying out a box: its border-box size, baselines from its border-box top, and its vertical margins
/// with everything that collapsed into them.
/// </summary>
internal readonly record struct BoxResult(
    float Width,
    float Height,
    float? FirstBaseline,
    float? LastBaseline,
    MarginStrut TopMargin,
    MarginStrut BottomMargin,
    bool CollapsesThrough);
