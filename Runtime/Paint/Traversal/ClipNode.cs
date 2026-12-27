#nullable enable
using HtmlUi.Css;
namespace HtmlUi.Paint;

/// <summary>
/// One clip of the paint sequence. Rect is in the clip box's local coordinates; Inverse maps a CSS
/// point back into them; Parent is the next clip outwards, or -1 for the outermost clip.
/// A polygon clip carries its resolved border-box points (and their triangulation) instead of a
/// rect; the Rect of a polygon node is the border box, kept for bounds only.
/// </summary>
internal readonly record struct ClipNode(ClipRect Rect, Affine2D Inverse, int Parent, ClipKind Kind, (float X, float Y)[] Polygon, int[] Triangles)
{
    /// <summary>Builds an overflow (rounded rect) clip.</summary>
    public ClipNode(ClipRect rect, Affine2D inverse, int parent) : this(rect, inverse, parent, ClipKind.Rect, [], [])
    {
    }

    /// <summary>True when this node cuts with a rect rather than a polygon.</summary>
    public bool IsRect => Kind == ClipKind.Rect;
}
