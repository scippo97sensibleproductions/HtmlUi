#nullable enable
namespace HtmlUi.Paint;

/// <summary>The clip of a containing block, and the scrolling since then that a box positioned against it must undo.</summary>
/// <param name="Clip">Clip node index in the sequence, or -1 for none.</param>
/// <param name="ScrollX">Accumulated scroll x to undo.</param>
/// <param name="ScrollY">Accumulated scroll y to undo.</param>
internal readonly record struct EscapeState(int Clip, float ScrollX, float ScrollY)
{
    /// <summary>Same state with more scroll accumulated.</summary>
    public EscapeState Scrolled(float x, float y) => new(Clip, ScrollX + x, ScrollY + y);
}
