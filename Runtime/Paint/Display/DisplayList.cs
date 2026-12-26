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
    public PaintVertex[] Vertices => vertices;

    /// <summary>Number of valid vertices.</summary>
    public int VertexCount { get; private set; }

    /// <summary>Triangle indices over <see cref="Vertices"/>.</summary>
    public int[] Indices => indices;

    /// <summary>Number of valid indices (three per triangle).</summary>
    public int IndexCount { get; private set; }

    /// <summary>Draw calls in order, grouped by texture.</summary>
    public IReadOnlyList<DrawBatch> Batches => batches;

    /// <summary>Resets counts but keeps array capacity, so a repaint after a small change does not allocate.</summary>
    public void Clear()
    {
        VertexCount = 0;
        IndexCount = 0;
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
            batches.Add(new DrawBatch { Texture = TextureRef.None, IndexStart = IndexCount, IndexCount = 0 });
        int bi = Batches.Count - 1;
        var batch = Batches[bi];
        batch.IndexCount += 3;
        batches[bi] = batch;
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
            batches.Add(new DrawBatch { Texture = texture, IndexStart = IndexCount, IndexCount = 0 });
            return;
        }

        if (texture.Kind == TextureKind.None) return;

        DrawBatch last = Batches[Batches.Count - 1];
        if (last.Texture.Equals(texture)) return;
        if (last.Texture.Kind == TextureKind.None || last.IndexCount == 0)
        {
            last.Texture = texture;
            batches[^1] = last;
            return;
        }

        batches.Add(new DrawBatch { Texture = texture, IndexStart = IndexCount, IndexCount = 0 });
    }
}
