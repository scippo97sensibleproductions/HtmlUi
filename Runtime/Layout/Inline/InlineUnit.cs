#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// Content that cannot be broken: what lies between two places where a line may end. Width includes TrailingSpace, the
/// width of the spaces at its end, which do not count when the unit is the last of its line.
/// </summary>
internal readonly record struct InlineUnit(InlinePosition Start, InlinePosition End, float Width, float TrailingSpace, bool ForcedEnd);
