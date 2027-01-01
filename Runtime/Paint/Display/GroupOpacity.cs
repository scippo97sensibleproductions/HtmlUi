#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Makes a box with an opacity below 1 fade as one picture. The shapes of a group are written as if it were opaque.
/// When the group ends, there are two ways. If none of its shapes overlap, the opacity goes into their colours, which
/// gives the same picture for free. Otherwise the group is drawn into a layer, and one quad shows that layer on the page.
/// </summary>
internal sealed class GroupOpacity
{
    /// <summary>Every shape is compared with the ones before it, so groups with more shapes just get a layer.</summary>
    private const int MaxCompared = 256;

    /// <summary>The groups around the current shape, outermost first.</summary>
    private readonly List<Open> open = [];

    /// <summary>Shapes of all open groups, except of those that already need a layer.</summary>
    private readonly List<DeviceRect> shapes = [];

    /// <summary>Vertices that are drawn into a layer, as ranges. The opacity of a group around them does not touch them.</summary>
    private readonly List<(int First, int End)> layered = [];
    private readonly LayerPacker packer = new();
    private DisplayList output = new();

    /// <summary>One group that has not ended yet.</summary>
    private struct Open
    {
        public float Opacity;
        public CssFilters? Filter;
        public int FirstVertex, FirstIndex, FirstShape, FirstLayered;

        /// <summary>The highest layer that is shown inside this group.</summary>
        public int HighestLayer;

        /// <summary>True as soon as two shapes overlap.</summary>
        public bool Overlaps;

        /// <summary>Everything the group draws.</summary>
        public DeviceRect Bounds;
    }

    /// <summary>True inside a group; shapes elsewhere need not be reported.</summary>
    public bool IsActive => open.Count > 0;

    /// <summary>Starts a display list for a page of a size in device px, or 0 when it is not known.</summary>
    public void Begin(DisplayList list, float width, float height)
    {
        output = list;
        open.Clear();
        shapes.Clear();
        layered.Clear();
        packer.Begin(width, height);
    }

    /// <summary>All shapes until the matching <see cref="End"/> belong to the group.</summary>
    public void Start(float opacity) => Start(opacity, null);

    /// <summary>Starts a group that also carries a filter; filtered groups always go through a layer.</summary>
    public void Start(float opacity, CssFilters? filter) => open.Add(new Open
    {
        Opacity = opacity, Filter = filter, FirstVertex = output.VertexCount, FirstIndex = output.IndexCount,
        FirstShape = shapes.Count, FirstLayered = layered.Count, Bounds = DeviceRect.Empty,
    });

    /// <summary>Reports one shape: the parts that have a colour, and the area its quads cover, which is a little more.</summary>
    public void Add(ReadOnlySpan<DeviceRect> parts, in DeviceRect drawn)
    {
        var group = open[^1];
        group.Bounds = group.Bounds.Union(drawn);
        int end = shapes.Count;
        for (int i = 0; i < parts.Length && !group.Overlaps; i++)
        {
            if (parts[i].IsEmpty) continue;
            group.Overlaps = end - group.FirstShape >= MaxCompared || IsAnyBelow(parts[i], group.FirstShape, end);
            shapes.Add(parts[i]);
        }
        if (group.Overlaps) Forget(group);
        open[^1] = group;
    }

    /// <summary>Reports that shapes of the current group overlap which were reported as one.</summary>
    public void AddOverlap()
    {
        var group = open[^1];
        group.Overlaps = true;
        Forget(group);
        open[^1] = group;
    }

    /// <summary>Ends the innermost group and applies its opacity.</summary>
    public void End()
    {
        var group = open[^1];
        open.RemoveAt(open.Count - 1);
        if (output.IndexCount == group.FirstIndex) return;
        float grow = group.Filter?.MaxBlur ?? 0f;
        var bounds = new DeviceRect(MathF.Floor(group.Bounds.Left - grow), MathF.Floor(group.Bounds.Top - grow), MathF.Ceiling(group.Bounds.Right + grow), MathF.Ceiling(group.Bounds.Bottom + grow));
        var visible = packer.Visible(bounds);
        int layer = 0;
        float moveX = 0f, moveY = 0f;
        bool needsLayer = group.Filter != null || group.Overlaps;
        bool isLayer = needsLayer && !visible.IsEmpty && packer.TryPlace(bounds, group.HighestLayer, out layer, out moveX, out moveY);
        if (isLayer)
        {
            if (moveX != 0f || moveY != 0f) Move(group, moveX, moveY);
            layered.RemoveRange(group.FirstLayered, layered.Count - group.FirstLayered);
            layered.Add((group.FirstVertex, output.VertexCount));
            output.MoveToLayer(group.FirstIndex, layer);
            AddLayerQuad(visible, layer, moveX, moveY, group.Opacity, group.Filter);
        }
        else Fade(group);
        if (open.Count > 0) Join(group, isLayer, visible, Math.Max(layer, group.HighestLayer));
        else shapes.Clear();
    }

    /// <summary>What an ended group means for the one around it: a layer is one shape there, everything else stays as it is.</summary>
    private void Join(in Open inner, bool isLayer, in DeviceRect visible, int highestLayer)
    {
        var outer = open[^1];
        outer.HighestLayer = Math.Max(outer.HighestLayer, highestLayer);
        if (isLayer)
        {
            open[^1] = outer;
            Add([visible], visible);
            return;
        }
        outer.Bounds = outer.Bounds.Union(inner.Bounds);
        outer.Overlaps |= inner.Overlaps || shapes.Count - outer.FirstShape > MaxCompared;
        for (int i = inner.FirstShape; i < shapes.Count && !outer.Overlaps; i++)
            outer.Overlaps = IsAnyBelow(shapes[i], outer.FirstShape, inner.FirstShape);
        if (outer.Overlaps) Forget(outer);
        open[^1] = outer;
    }

    /// <summary>Drops the shapes of a group that needs a layer anyway.</summary>
    private void Forget(in Open group) => shapes.RemoveRange(group.FirstShape, shapes.Count - group.FirstShape);

    private bool IsAnyBelow(in DeviceRect shape, int first, int end)
    {
        for (int i = end - 1; i >= first; i--)
            if (shapes[i].Overlaps(shape)) return true;
        return false;
    }

    /// <summary>The cheap way: multiplies the opacity into the colours.</summary>
    private void Fade(in Open group)
    {
        int next = group.FirstLayered;
        for (int i = group.FirstVertex; i < output.VertexCount; i++)
        {
            if (SkipLayered(ref i, ref next)) continue;
            output.VertexRefAt(i).A *= group.Opacity;
        }
    }

    /// <summary>Moves a group to its place in the layer. Only positions change: clips and shading are relative to their shapes.</summary>
    private void Move(in Open group, float x, float y)
    {
        int next = group.FirstLayered;
        for (int i = group.FirstVertex; i < output.VertexCount; i++)
        {
            if (SkipLayered(ref i, ref next)) continue;
            ref var vertex = ref output.VertexRefAt(i);
            vertex.X += x;
            vertex.Y += y;
            if (vertex.Mode != (float)PaintMode.Layer) continue;
            vertex.U -= x;
            vertex.V -= y;
        }
    }

    /// <summary>Jumps to the last vertex of a range that is drawn into a layer of its own; false elsewhere.</summary>
    private bool SkipLayered(ref int vertex, ref int next)
    {
        if (next >= layered.Count || vertex != layered[next].First) return false;
        vertex = layered[next++].End - 1;
        return true;
    }

    /// <summary>One quad in whole px that shows the group on the page, or in the layer of the group around it.</summary>
    private void AddLayerQuad(in DeviceRect rect, int layer, float moveX, float moveY, float opacity, CssFilters? filter = null)
    {
        output.StartBatch(TextureRef.Layer(layer));
        var vertex = new PaintVertex
        {
            R = 1f, G = 1f, B = 1f, A = opacity, U = moveX, V = moveY, Mode = (float)PaintMode.Layer,
            HX = 1e6f, HY = 1e6f, CHX = 1e6f, CHY = 1e6f, AX = 1f, AY = 1f, CAX = 1f, CAY = 1f,
        };
        if (filter != null) ApplyFilterToVertex(ref vertex, filter, rect);
        int first = AddCorner(vertex, rect.Left, rect.Top);
        AddCorner(vertex, rect.Right, rect.Top);
        AddCorner(vertex, rect.Right, rect.Bottom);
        AddCorner(vertex, rect.Left, rect.Bottom);
        output.AddTriangle(first, first + 1, first + 2);
        output.AddTriangle(first, first + 2, first + 3);
    }

    /// <summary>
    /// Stamps the filter onto the layer quad. The Layer mode leaves LX/LY, the corner radii, the border
    /// widths and the clip radii unused, so the composed 4x3 colour matrix rides there (row-major R,G,B,A
    /// with the offset column last): LX=m00 LY=m01 RTL=m02 RTR=m03(offset) | RBR=m10 RBL=m11 BT=m12
    /// BR=m13 | BB=m20 BL=m21 CRTL=m22 CRTR=m23 | CRBR=m30 CRBL=m31 AX=m32 AY=m33. CHX becomes the
    /// "has filter" flag (1e6 without one); the blur radius goes into Blur.
    /// </summary>
    private static void ApplyFilterToVertex(ref PaintVertex vertex, CssFilters filter, in DeviceRect rect)
    {
        float[] m = LayerFilter.Matrix(filter);
        vertex.LX = m[0];
        vertex.LY = m[1];
        vertex.RTL = m[2];
        vertex.RTR = m[3];
        vertex.RBR = m[4];
        vertex.RBL = m[5];
        vertex.BT = m[6];
        vertex.BR = m[7];
        vertex.BB = m[8];
        vertex.BL = m[9];
        vertex.CRTL = m[10];
        vertex.CRTR = m[11];
        vertex.CRBR = m[12];
        vertex.CRBL = m[13];
        vertex.AX = m[14];
        vertex.AY = m[15];
        // CAX/CAY keep the clip ramp the Layer case multiplies by; they were set to 1 above.
        vertex.CHX = 1f;
        vertex.Blur = filter.MaxBlur;
        _ = rect;
    }

    private int AddCorner(PaintVertex vertex, float x, float y)
    {
        (vertex.X, vertex.Y) = (x, y);
        return output.AddVertex(vertex);
    }
}
