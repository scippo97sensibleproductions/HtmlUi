#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HtmlUi.Engine;
using HtmlUi.Paint;
using UnityEngine;
using UnityEngine.Rendering;

namespace HtmlUi.Unity;

/// <summary>Draws one display list into the gamma render texture through drawn meshes and a reusable block.</summary>
internal sealed class HtmlUiRenderer : IDisposable
{
    /// <summary>Viewport size uniform.</summary>
    private static readonly int ViewportId = Shader.PropertyToID("_HtmlUiViewport");

    /// <summary>Batch texture uniform.</summary>
    private static readonly int TextureId = Shader.PropertyToID("_HtmlUiTexture");

    /// <summary>Vertical flip uniform.</summary>
    private static readonly int FlipVId = Shader.PropertyToID("_HtmlUiFlipV");

    /// <summary>Repeat tiling uniform.</summary>
    private static readonly int RepeatId = Shader.PropertyToID("_HtmlUiRepeat");

    /// <summary>Nearest filtering uniform.</summary>
    private static readonly int PixelatedId = Shader.PropertyToID("_HtmlUiPixelated");

    /// <summary>sRGB-decode uniform for runtime textures.</summary>
    private static readonly int IsSrgbId = Shader.PropertyToID("_HtmlUiTextureIsSrgb");

    private const int MinVertexCapacity = 1024;
    private const int MinIndexCapacity = 3072;
    private const int MaxVertices = 1 * 1024 * 1024;
    private const int MaxIndices = 4 * 1024 * 1024;

    /// <summary>Page material (HtmlUi.shader).</summary>
    private readonly Material pageMaterial;

    /// <summary>Reused property block for per-draw uniforms.</summary>
    private readonly MaterialPropertyBlock block = new();
    private readonly CommandBuffer commandBuffer = new() { name = "HtmlUiPage" };
    private readonly Mesh mesh;
    private readonly VertexAttributeDescriptor[] attributes;

    private int vertexCapacity;
    private int indexCapacity;
    private SubMeshDescriptor[] subMeshes = new SubMeshDescriptor[8];
    private int width;
    private int height;
    private RenderTexture? target;

    /// <summary>Textures of the frame being drawn for boxes that fade as one picture; layer 1 is first.</summary>
    private readonly List<RenderTexture> layers = new();
    private bool disposed;
    private bool reportedTooLarge;
    /// <summary>The list and version the mesh holds; a reloaded page brings another list.</summary>
    private DisplayList? syncedList;
    private int syncedVersion;

    /// <summary>Creates a renderer with its own dynamic mesh and shared page material.</summary>
    public HtmlUiRenderer(Material pageMaterial)
    {
        this.pageMaterial = pageMaterial;
        mesh = new Mesh { name = "HtmlUiPageMesh", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        attributes = CreateAttributes();
        if (VertexStrideBytes() != Marshal.SizeOf<PaintVertex>())
            Debug.LogError("[HtmlUi] vertex layout mismatch: descriptors != PaintVertex size.");
    }

    /// <summary>The render texture pages draw into.</summary>
    public RenderTexture? Target => target;

    /// <summary>True when the target exists and was created by the GPU.</summary>
    public bool TargetValid => target != null && target.IsCreated();

    /// <summary>Creates or recreates the target at the size; returns true when it changed.</summary>
    public bool EnsureTarget(int newWidth, int newHeight)
    {
        // SystemInfo-maxTextureSize.html: Unity itself stops at 16384, whatever the device reports.
        int maxSide = Mathf.Min(SystemInfo.maxTextureSize, 16384);
        newWidth = Mathf.Clamp(newWidth, 1, maxSide);
        newHeight = Mathf.Clamp(newHeight, 1, maxSide);
        if (target != null && width == newWidth && height == newHeight && target.IsCreated()) return false;
        if (target != null) { target.Release(); UnityObjects.Release(target); }
        width = newWidth; height = newHeight;
        target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
        {
            name = "HtmlUiPageTarget",
            hideFlags = HideFlags.DontSave,
        };
        target.Create();
        return true;
    }

    /// <summary>Draws the page into the existing target; never resizes it.</summary>
    public void Render(UiPage page, HtmlUiTextures textures)
    {
        if (disposed || page == null || textures == null || target == null || !target.IsCreated()) return;
        DisplayList list = page.DisplayList;
        if (list == null) { ClearTarget(); return; }
        if (list.VertexCount > MaxVertices || list.IndexCount > MaxIndices)
        {
            if (!reportedTooLarge)
            {
                reportedTooLarge = true;
                Debug.LogError("[HtmlUi] display list exceeds renderer limits (" + list.VertexCount + " vertices, " + list.IndexCount + " indices); frame skipped.");
            }
            ClearTarget();
            return;
        }
        if (list.VertexCount == 0 || list.IndexCount == 0) { ClearTarget(); return; }
        SyncMesh(list);

        textures.SyncGlyphPages(page.Atlas);
        commandBuffer.Clear();
        float flipSign = SystemInfo.graphicsUVStartsAtTop ? 1f : -1f;
        block.SetVector(ViewportId, new Vector4(width, height, flipSign, 0f));

        // RenderTexture.GetTemporary.html: Unity keeps a few of them for the next frame and frees them when nothing fades any more.
        for (int i = 0; i < list.LayerCount; i++)
            layers.Add(RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear));
        // Layers first, so the page is never left and loaded again, which is slow on phones.
        for (int layer = 1; layer <= layers.Count; layer++) DrawLayer(layer, layers[layer - 1], page, textures);
        DrawLayer(0, target, page, textures);
        Graphics.ExecuteCommandBuffer(commandBuffer);
        foreach (RenderTexture layer in layers) RenderTexture.ReleaseTemporary(layer);
        layers.Clear();
    }

    /// <summary>Clears one texture and draws the batches that belong into it.</summary>
    private void DrawLayer(int layer, RenderTexture into, UiPage page, HtmlUiTextures textures)
    {
        DisplayList list = page.DisplayList;
        commandBuffer.SetRenderTarget(into);
        commandBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f));
        for (int i = 0; i < list.Batches.Count; i++)
        {
            DrawBatch batch = list.Batches[i];
            if (batch.IndexCount <= 0 || batch.Layer != layer) continue;
            ResolvedTexture resolved = batch.Texture.Kind == TextureKind.Layer
                ? new ResolvedTexture(layers[batch.Texture.Id - 1], false, false, false, false)
                : textures.Resolve(batch.Texture, page.Atlas, page.Baked);
            // A batch also holds shapes that need no texture. Texture2D-blackTexture.html: it is transparent, so only the picture is missing.
            block.SetTexture(TextureId, resolved.Texture != null ? resolved.Texture : Texture2D.blackTexture);
            block.SetFloat(FlipVId, resolved.FlipV ? 1f : 0f);
            block.SetFloat(RepeatId, resolved.Repeat ? 1f : 0f);
            block.SetFloat(PixelatedId, resolved.Pixelated ? 1f : 0f);
            block.SetFloat(IsSrgbId, resolved.IsSrgb ? 1f : 0f);
            commandBuffer.DrawMesh(mesh, Matrix4x4.identity, pageMaterial, i, 0, block);
        }
    }

    /// <summary>Releases the mesh, target and command buffer.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (target != null) { target.Release(); UnityObjects.Release(target); target = null; }
        UnityObjects.Release(mesh);
        commandBuffer.Dispose();
    }

    /// <summary>Total bytes of the vertex layout; equals Marshal.SizeOf PaintVertex.</summary>
    internal static int VertexStrideBytes()
    {
        int total = 0;
        foreach (var attribute in CreateAttributes()) total += attribute.dimension * 4;
        return total;
    }

    /// <summary>Builds the 140-byte vertex layout for PaintVertex without gaps.</summary>
    internal static VertexAttributeDescriptor[] CreateAttributes()
    {
        return new[]
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord4, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord5, VertexAttributeFormat.Float32, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord6, VertexAttributeFormat.Float32, 4, 0),
        };
    }

    /// <summary>Clears the gamma target to transparent before drawing.</summary>
    private void ClearTarget()
    {
        commandBuffer.Clear();
        commandBuffer.SetRenderTarget(target);
        commandBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f));
        Graphics.ExecuteCommandBuffer(commandBuffer);
    }

    /// <summary>Copies vertices/indices into the mesh buffers, growing them when needed; skips a list that was not rebuilt, as when only a runtime texture changed.</summary>
    private void SyncMesh(DisplayList list)
    {
        if (ReferenceEquals(list, syncedList) && list.Version == syncedVersion) return;
        int vertexCount = list.VertexCount;
        int indexCount = list.IndexCount;
        const MeshUpdateFlags Unchecked = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds;
        if (EnsureCapacity(vertexCount, indexCount))
        {
            mesh.SetVertexBufferParams(vertexCapacity, attributes);
            mesh.SetIndexBufferParams(indexCapacity, IndexFormat.UInt32);
        }
        // The managed arrays are now IReadOnlyList<T> views; materialize plain arrays for the
        // Set*BufferData(T[]) overloads (indices widen to uint, matching IndexFormat.UInt32).
        var vertices = new PaintVertex[vertexCount];
        var indices = new uint[indexCount];
        for (int i = 0; i < vertexCount; i++) vertices[i] = list.VertexAt(i);
        for (int i = 0; i < indexCount; i++) indices[i] = (uint)list.IndexAt(i);
        mesh.SetVertexBufferData(vertices, 0, 0, vertexCount, 0, Unchecked);
        mesh.SetIndexBufferData(indices, 0, 0, indexCount, Unchecked);
        SetBatches(list.Batches, vertexCount, Unchecked);
        syncedList = list;
        syncedVersion = list.Version;
    }

    /// <summary>
    /// One sub-mesh per batch, all set in one call so that old and new ranges never overlap. Their number only grows,
    /// with empty ones at the end: Unity cuts the index buffer when sub-meshes are removed.
    /// </summary>
    private void SetBatches(IReadOnlyList<DrawBatch> batches, int vertexCount, MeshUpdateFlags flags)
    {
        if (subMeshes.Length < batches.Count) subMeshes = new SubMeshDescriptor[Grow(subMeshes.Length, batches.Count)];
        var bounds = new Bounds(new Vector3(width / 2f, height / 2f), new Vector3(width, height, 1f));
        for (int i = 0; i < subMeshes.Length; i++)
        {
            bool used = i < batches.Count;
            subMeshes[i] = new SubMeshDescriptor(used ? batches[i].IndexStart : 0, used ? batches[i].IndexCount : 0, MeshTopology.Triangles)
            {
                bounds = bounds,
                firstVertex = 0,
                vertexCount = used ? vertexCount : 0,
            };
        }
        mesh.SetSubMeshes(subMeshes, flags);
        mesh.bounds = bounds;
    }

    /// <summary>Grows mesh buffers to fit; true when they changed and must be re-parameterised.</summary>
    private bool EnsureCapacity(int vertexCount, int indexCount)
    {
        if (vertexCapacity >= vertexCount && indexCapacity >= indexCount) return false;
        vertexCapacity = Grow(vertexCapacity < MinVertexCapacity ? MinVertexCapacity : vertexCapacity, vertexCount);
        indexCapacity = Grow(indexCapacity < MinIndexCapacity ? MinIndexCapacity : indexCapacity, indexCount);
        return true;
    }

    /// <summary>Next power-of-two capacity at least <paramref name="needed"/>.</summary>
    private static int Grow(int current, int needed)
    {
        int capacity = Math.Max(current, 1);
        while (capacity < needed)
        {
            int next = capacity * 2;
            if (next <= capacity) { capacity = needed; break; }
            capacity = next;
        }
        return capacity;
    }
}
