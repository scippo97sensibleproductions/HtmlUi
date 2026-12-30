#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>Device-px vertices plus draw batches; arrays grow by doubling so rebuilds after Clear stay allocation-free.</summary>
public sealed class DisplayList
{
    private PaintVertex[] vertices = new PaintVertex[256];
    private int[] indices = new int[512];
    private readonly List<DrawBatch> batches = [];

    /// <summary>The buffers themselves, because a graphics card takes them over without a copy. Read them, up to the counts.</summary>
    public IReadOnlyList<PaintVertex> Vertices => vertices;

    /// <summary>Number of valid vertices.</summary>
    public int VertexCount { get; private set; }

    /// <summary>Triangle indices over <see cref="Vertices"/>.</summary>
    public IReadOnlyList<int> Indices => indices;

    /// <summary>Number of valid indices (three per triangle).</summary>
    public int IndexCount { get; private set; }

    /// <summary>Draw calls in order, grouped by texture.</summary>
    public IReadOnlyList<DrawBatch> Batches => batches;

    /// <summary>Number of layers that batches are drawn into before the page; 0 unless overlapping shapes fade together.</summary>
    public int LayerCount { get; private set; }

    /// <summary>Goes up with every rebuild, so that a renderer knows whether it already holds this content. Counts cannot tell: a moved or recoloured shape keeps them.</summary>
    public int Version { get; private set; }

    /// <summary>The vertex at an index in the buffer.</summary>
    public PaintVertex VertexAt(int index) => vertices[index];

    /// <summary>Writes the vertex at an index in the buffer.</summary>
    public void SetVertexAt(int index, PaintVertex vertex) => vertices[index] = vertex;

    /// <summary>A reference to the vertex at an index in the buffer, for in-place edits.</summary>
    public ref PaintVertex VertexRefAt(int index) => ref vertices[index];

    /// <summary>The raw vertex buffer, valid up to <see cref="VertexCount"/>; for renderers that take the array without copying.</summary>
    public ReadOnlySpan<PaintVertex> VertexSpan => vertices.AsSpan(0, VertexCount);

    /// <summary>The index at an index in the buffer.</summary>
    public int IndexAt(int index) => indices[index];

    /// <summary>Writes the index at an index in the buffer.</summary>
    public void SetIndexAt(int index, int value) => indices[index] = value;

    /// <summary>The raw index buffer, valid up to <see cref="IndexCount"/>; for renderers that take the array without copying.</summary>
    public ReadOnlySpan<int> IndexSpan => indices.AsSpan(0, IndexCount);

    /// <summary>Resets counts but keeps array capacity, so a repaint after a small change does not allocate.</summary>
    public void Clear()
    {
        Version++;
        VertexCount = 0;
        IndexCount = 0;
        LayerCount = 0;
        batches.Clear();
    }

    /// <summary>Appends a vertex and returns its index.</summary>
    public int AddVertex(in PaintVertex vertex)
    {
        if (VertexCount == vertices.Length)
            Array.Resize(ref vertices, vertices.Length * 2);
        vertices[VertexCount] = vertex;
        return VertexCount++;
    }

    /// <summary>Appends one triangle of the current batch.</summary>
    public void AddTriangle(int a, int b, int c)
    {
        if (IndexCount + 3 > indices.Length)
            Array.Resize(ref indices, Math.Max(indices.Length * 2, IndexCount + 3));
        if (Batches.Count == 0)
            batches.Add(new DrawBatch(TextureRef.None, IndexCount, 0));
        int bi = Batches.Count - 1;
        batches[bi] = Batches[bi].WithCount(Batches[bi].IndexCount + 3);
        indices[IndexCount++] = a;
        indices[IndexCount++] = b;
        indices[IndexCount++] = c;
    }

    /// <summary>
    /// Starts a new batch when the texture changes. Solid geometry never needs a texture, so it joins whatever
    /// batch is current, and an all-solid batch takes over the first real texture that follows it.
    /// </summary>
    public void UseTexture(TextureRef texture)
    {
        if (Batches.Count == 0)
        {
            batches.Add(new DrawBatch(texture, IndexCount, 0));
            return;
        }

        if (texture.Kind == TextureKind.None) return;

        DrawBatch last = Batches[Batches.Count - 1];
        if (last.Texture.Equals(texture)) return;
        if (last.Texture.Kind == TextureKind.None || last.IndexCount == 0)
        {
            batches[^1] = last.WithTexture(texture);
            return;
        }

        StartBatch(texture);
    }

    /// <summary>Starts a new batch in any case.</summary>
    internal void StartBatch(TextureRef texture) => batches.Add(new DrawBatch(texture, IndexCount, 0));

    /// <summary>Draws all triangles from an index on into a layer, except those that already have one. The next shape must start a new batch.</summary>
    internal void MoveToLayer(int firstIndex, int layer)
    {
        LayerCount = Math.Max(LayerCount, layer);
        int i = batches.Count - 1;
        for (; i >= 0 && batches[i].IndexStart >= firstIndex; i--)
            if (batches[i].Layer == 0) batches[i] = batches[i].From(batches[i].IndexStart, layer);
        if (i < 0 || batches[i].IndexStart + batches[i].IndexCount <= firstIndex) return;
        // The group started in the middle of a batch.
        var shared = batches[i];
        batches[i] = shared.WithCount(firstIndex - shared.IndexStart);
        batches.Insert(i + 1, shared.From(firstIndex, layer));
    }
}
