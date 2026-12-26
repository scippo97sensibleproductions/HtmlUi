#nullable enable
using System;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Materials, renderer, surface and current size for page display.</summary>
internal sealed class PageDisplay : IDisposable
{
    private readonly Material? pageMaterial;
    private readonly Material? compositeMaterial;
    private readonly HtmlUiRenderer? renderer;
    private readonly HtmlUiSurface? surface;
    private int width;
    private int height;
    private bool disposed;

    /// <summary>Creates the display under a parent at the given size.</summary>
    public PageDisplay(Transform parent, int sortingOrder, int initialWidth, int initialHeight)
    {
        var pageShader = Resources.Load<Shader>("HtmlUi/HtmlUi");
        var compositeShader = Resources.Load<Shader>("HtmlUi/HtmlUiComposite");
        if (pageShader == null || compositeShader == null)
        {
            Debug.LogError("[HtmlUi] shaders missing under Resources/HtmlUi; page not shown.");
            return;
        }
        pageMaterial = new Material(pageShader) { name = "HtmlUiPageMaterial", hideFlags = HideFlags.DontSave };
        compositeMaterial = new Material(compositeShader) { name = "HtmlUiCompositeMaterial", hideFlags = HideFlags.DontSave };
        renderer = new HtmlUiRenderer(pageMaterial);
        surface = new HtmlUiSurface(parent, compositeMaterial, sortingOrder, initialWidth, initialHeight);
        width = initialWidth;
        height = initialHeight;
        renderer.EnsureTarget(initialWidth, initialHeight);
    }

    /// <summary>True when the render target exists and was created by the GPU.</summary>
    public bool TargetValid => renderer != null && renderer.TargetValid;

    /// <summary>Applies a new size to target and surface; returns true when it changed.</summary>
    public bool Resize(int newWidth, int newHeight)
    {
        if (renderer == null) return false;
        if (newWidth == width && newHeight == height) return false;
        width = newWidth;
        height = newHeight;
        renderer.EnsureTarget(newWidth, newHeight);
        surface?.SetSize(newWidth, newHeight);
        return true;
    }

    /// <summary>Ensures the target exists, draws the page and shows it.</summary>
    public void Draw(LoadedPage loaded)
    {
        if (disposed || renderer == null || loaded?.Page == null) return;
        renderer.EnsureTarget(width, height);
        renderer.Render(loaded.Page, loaded.Textures);
        loaded.Textures.PruneBaked(loaded.Page.Baked);
        if (surface != null && renderer.Target != null) surface.SetTexture(renderer.Target);
    }

    /// <summary>Shows or hides the page on the screen.</summary>
    public bool Visible
    {
        set { if (surface != null) surface.Visible = value; }
    }

    /// <summary>Forwards sorting order to the surface.</summary>
    public void SetSortingOrder(int order)
    {
        if (surface != null) surface.SortingOrder = order;
    }

    /// <summary>Releases materials, renderer and surface.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        surface?.Dispose();
        renderer?.Dispose();
        UnityObjects.Release(pageMaterial);
        UnityObjects.Release(compositeMaterial);
    }
}
