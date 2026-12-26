#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// One entry of the flattened inline content. Text covers its characters, Atomic exactly one
/// (<see cref="InlineContent.AtomicChar"/>), all other kinds none: their Start is where they sit between characters.
/// </summary>
internal readonly record struct InlineItem(InlineItemKind Kind, LayoutBox Box, int Start, int Length = 0)
{
    /// <summary>First character index after this item.</summary>
    public int End => Start + Length;

    /// <summary>The inline box or container this item sits in.</summary>
    public LayoutBox Owner => Box.Parent!;
}
