#nullable enable
using System;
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

    /// <summary>Triangulations by resolved polygon and box size, kept across builds; the 0.1.3 bug was keying by size alone.</summary>
    private readonly Dictionary<TriangulationKey, int[]> triangulations = [];

    private const int MaxTriangulations = 256;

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
            var key = new TriangulationKey(w, h, points);
            if (!triangulations.TryGetValue(key, out var triangles))
            {
                PolygonTriangulation.Triangulate(points, scratchTriangles);
                triangles = scratchTriangles.ToArray();
                if (triangulations.Count >= MaxTriangulations) triangulations.Clear();
                triangulations.Add(key, triangles);
            }
            var rectOfBox = new ClipRect(0f, 0f, w, h, default, own.World);
            polygon = Add(new ClipNode(rectOfBox, own.World.Invert(), polygon, ClipKind.Polygon, points, triangles));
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

    /// <summary>A resolved polygon at one box size; equality and hash cover every point, so different shapes never collide.</summary>
    private readonly struct TriangulationKey : IEquatable<TriangulationKey>
    {
        private readonly float width;
        private readonly float height;
        private readonly (float X, float Y)[] points;

        public TriangulationKey(float width, float height, (float X, float Y)[] points)
        {
            this.width = width;
            this.height = height;
            this.points = points;
        }

        public bool Equals(TriangulationKey other)
        {
            if (width != other.width || height != other.height || points.Length != other.points.Length) return false;
            for (int i = 0; i < points.Length; i++)
                if (!points[i].Equals(other.points[i])) return false;
            return true;
        }

        public override bool Equals(object? obj) => obj is TriangulationKey other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(width);
            hash.Add(height);
            foreach (var point in points) hash.Add(point);
            return hash.ToHashCode();
        }
    }

    /// <summary>Empties steps, clips and the box maps for the next build. Triangulations are pure, so they stay.</summary>
    public void Clear()
    {
        Steps.Clear();
        Clips.Clear();
        Groups.Clear();
        clipOfBox.Clear();
        polygonOfBox.Clear();
    }
}
