#nullable enable
namespace HtmlUi.Paint;

/// <summary>
/// The clips of a containing block, and the scrolling since then that a box positioned against
/// it must undo. The rect clip is the containing block's overflow clip: an absolutely or fixed
/// positioned box escapes the overflow clips of the boxes in between. The polygon clip is the
/// chain of clip-paths that still applies to such a box: in CSS a clip-path clips its whole
/// subtree, positioned descendants included, without making the box a containing block.
/// </summary>
/// <param name="Clip">Overflow clip node index in the sequence, or -1 for none.</param>
/// <param name="PolygonClip">Innermost clip-path node index in the sequence, or -1 for none.</param>
/// <param name="ScrollX">Accumulated scroll x to undo.</param>
/// <param name="ScrollY">Accumulated scroll y to undo.</param>
internal readonly record struct EscapeState(int Clip, int PolygonClip, float ScrollX, float ScrollY)
{
    /// <summary>Same state with more scroll accumulated.</summary>
    public EscapeState Scrolled(float x, float y) => new(Clip, PolygonClip, ScrollX + x, ScrollY + y);

    /// <summary>The state a box adds to its own clips as a containing block.</summary>
    public EscapeState WithClips(int clip, int polygonClip) => new(clip, polygonClip, ScrollX, ScrollY);
}
