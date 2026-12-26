#nullable enable
namespace HtmlUi.Paint;

/// <summary>
/// One paint step of a box. Decoration is its background and border, Content its image, Text its own text, which
/// scrolls with the content and is clipped like it, and Scrollbar its thumb above all descendants.
/// </summary>
internal enum PaintPhase
{
    Decoration,
    Content,
    Text,
    Scrollbar,
}
