#nullable enable
namespace HtmlUi.Layout;

/// <summary>One line: its content without the hanging spaces at the end is Width wide.</summary>
internal readonly record struct InlineLine(InlinePosition Start, InlinePosition End, float Width, bool ForcedEnd)
{
    /// <summary>Text box in whose style an ellipsis follows the content; null when nothing was cut.</summary>
    public LayoutBox? Ellipsis { get; init; }

    /// <summary>Where the line ended before the ellipsis cut it; equal to End otherwise.</summary>
    public InlinePosition FullEnd { get; init; } = End;
}
