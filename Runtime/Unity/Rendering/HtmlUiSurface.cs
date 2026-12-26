#nullable enable
using System;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Overlay canvas with one quad that composites the page texture for display.</summary>
internal sealed class HtmlUiSurface : IDisposable
{
    private readonly GameObject canvasObject;
    private readonly Canvas canvas;
    private readonly CanvasRenderer renderer;
    private readonly Mesh quad;
    private Texture? shown;
    private int quadWidth;
    private int quadHeight;
    private bool disposed;

    /// <summary>Creates the canvas under a parent at the given size.</summary>
    public HtmlUiSurface(Transform parent, Material compositeMaterial, int sortingOrder, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(compositeMaterial);
        canvasObject = new GameObject("HtmlUiCanvas") { hideFlags = HideFlags.DontSave };
        if (parent != null) canvasObject.transform.SetParent(parent, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var quadObject = new GameObject("HtmlUiQuad") { hideFlags = HideFlags.DontSave };
        quadObject.transform.SetParent(canvasObject.transform, false);
        var rect = quadObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        renderer = quadObject.AddComponent<CanvasRenderer>();
        quad = new Mesh { name = "HtmlUiQuadMesh", hideFlags = HideFlags.DontSave };
        renderer.materialCount = 1;
        renderer.SetMaterial(compositeMaterial, 0);
        SetSize(width, height);
    }

    /// <summary>The canvas game object this surface owns.</summary>
    public GameObject CanvasObject => canvasObject;

    /// <summary>Overlay sorting order; lower draws first.</summary>
    public int SortingOrder
    {
        get => canvas != null ? canvas.sortingOrder : 0;
        set { if (canvas != null) canvas.sortingOrder = value; }
    }

    /// <summary>Shows or hides the canvas without giving up what it holds.</summary>
    public bool Visible
    {
        set { if (canvas != null) canvas.enabled = value; }
    }

    /// <summary>Points the quad at a new page texture; unchanged textures are ignored.</summary>
    public void SetTexture(Texture texture)
    {
        if (disposed || renderer == null || texture == null) return;
        if (shown == texture) return;
        shown = texture;
        renderer.SetTexture(texture);
    }

    /// <summary>Rebuilds the quad at the canvas size when it changed.</summary>
    public void SetSize(int width, int height)
    {
        width = Mathf.Max(width, 1);
        height = Mathf.Max(height, 1);
        if (width == quadWidth && height == quadHeight) return;
        quadWidth = width; quadHeight = height;
        float hw = width * 0.5f;
        float hh = height * 0.5f;
        quad.vertices = new[]
        {
            new Vector3(-hw, -hh, 0f), new Vector3(hw, -hh, 0f),
            new Vector3(hw, hh, 0f), new Vector3(-hw, hh, 0f),
        };
        quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        quad.RecalculateBounds();
        renderer.SetMesh(quad);
    }

    /// <summary>Destroys the canvas and quad mesh this surface created.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        UnityObjects.Release(quad);
        UnityObjects.Release(canvasObject);
    }
}
