#nullable enable
using System.Collections.Generic;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>The paint order of one laid-out tree with the clips its steps refer to. The buffers are reused between builds.</summary>
internal sealed class PaintSequence
{
    /// <summary>Clip node per clipping box, so a box reached twice keeps one node.</summary>
    private readonly Dictionary<LayoutBox, int> clipOfBox = [];

    /// <summary>Polygon clip head per clipping box, beside its rect head.</summary>
    private readonly Dictionary<LayoutBox, int> polygonOfBox = [];

    /// <summary>Scratch triangulation of the polygon being registered.</summary>
    private readonly List<int> scratchTriangles = [];

    /// <summary>Steps in paint order.</summary>
    public List<PaintStep> Steps { get; } = [];

    /// <summary>Clips by index; a step names the innermost clip that applies to it.</summary>
    public List<ClipNode> Clips { get; } = [];

    /// <summary>Boxes that fade with all their descendants, each before the groups inside it.</summary>
    public List<OpacityGroup> Groups { get; } = [];

    /// <summary>
    /// The clip heads a box puts around itself and its subtree: an overflow rect cutting the
    /// padding box, and a clip-path polygon cutting the border box, each chaining onto the
    /// matching incoming chain (own.Clip rects, own.PolygonClip polygons). A box reached twice
    /// keeps the ones it has. Nothing is registered for a box with neither, so the common case
    /// costs no allocation.
    /// </summary>
    public (int Rect, int Polygon) ClipOf(LayoutBox box, in PaintStep own)
    {
        if (clipOfBox.TryGetValue(box, out int known)) return (known, polygonOfBox[box]);
        if (!BoxTransforms.ClipsChildren(box.Style) && box.Style.ClipPath is not { IsNone: false }) return (own.Clip, own.PolygonClip);
        int rect = own.Clip;
        if (BoxTransforms.ClipsChildren(box.Style))
        {
            var (x, y) = BoxGeometry.PaddingOrigin(box);
            var (width, height) = BoxGeometry.PaddingSize(box);
            var radii = BoxGeometry.InnerRadii(box, BoxGeometry.BorderRadii(box));
            rect = Add(new ClipNode(new ClipRect(x, y, width, height, radii, own.World), own.World.Invert(), rect));
        }
        int polygon = own.PolygonClip;
        if (box.Style.ClipPath is { } clipPath && !clipPath.IsNone)
        {
            float w = BoxTransforms.CleanSize(box.Width);
            float h = BoxTransforms.CleanSize(box.Height);
            var points = clipPath.Resolve(w, h);
            PolygonTriangulation.Triangulate(points, scratchTriangles);
            var rectOfBox = new ClipRect(0f, 0f, w, h, default, own.World);
            polygon = Add(new ClipNode(rectOfBox, own.World.Invert(), polygon, ClipKind.Polygon, points, scratchTriangles.ToArray()));
        }
        clipOfBox[box] = rect;
        polygonOfBox[box] = polygon;
        return (rect, polygon);
    }

    /// <summary>Appends a clip node and returns its index.</summary>
    private int Add(in ClipNode node)
    {
        Clips.Add(node);
        return Clips.Count - 1;
    }

    /// <summary>The innermost polygon clip of the chain starting at clip, or -1 when the chain has none.</summary>
    public int PolygonHeadOf(int clip)
    {
        while (clip >= 0)
        {
            if (clip >= Clips.Count) return -1;
            if (!Clips[clip].IsRect) return clip;
            clip = Clips[clip].Parent;
        }
        return -1;
    }

    /// <summary>True when the chain starting at clip contains a polygon (clip-path) clip.</summary>
    public bool HasPolygonClip(int clip) => PolygonHeadOf(clip) >= 0;

    /// <summary>Empties steps, clips and the box maps for the next build.</summary>
    public void Clear()
    {
        Steps.Clear();
        Clips.Clear();
        Groups.Clear();
        clipOfBox.Clear();
        polygonOfBox.Clear();
    }
}
