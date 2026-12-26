#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// What a parent tells a box before layout. Containing sizes are the basis of percentages, a NaN height is indefinite.
/// Forced sizes are border-box sizes decided by the parent (flex, absolute stretching) and win over the style.
/// IgnoreOwnHeight asks for the height of the content although the style has a height.
/// </summary>
internal readonly record struct LayoutInput(
    float ContainingWidth,
    float ContainingHeight,
    float AvailableWidth,
    WidthMode WidthMode,
    float? ForcedWidth = null,
    float? ForcedHeight = null,
    bool IgnoreOwnHeight = false);
