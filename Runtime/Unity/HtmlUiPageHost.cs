#nullable enable
using System;
using HtmlUi.Engine;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Decides when to load a page, update it or draw it.</summary>
internal sealed class HtmlUiPageHost : IDisposable
{
    private const string LogPrefix = "[HtmlUi] ";

    private readonly Transform parent;
    private readonly RuntimeTextures runtime;
    private readonly HtmlUiServices services;
    /// <summary>Defers loads/draws across the frame so listeners can request them safely.</summary>
    private readonly PageLifeCycle lifeCycle = new();

    private PageDisplay? display;
    private LoadedPage? loaded;
    private HtmlUiHotReload? hotReload;
    private string pagePath = "";
    private string loadedPath = "";
    private bool inputEnabled = true;
    private bool visible = true;
    /// <summary>Input feeding the page (settable by the view).</summary>
    private IHtmlUiInputSource inputSource = new DeviceInputSource();
    private TranslationTable? translation;
    private bool disposed;
    private int width;
    private int height;
    private double now;

    /// <summary>Creates a host under a parent with view-held runtime textures.</summary>
    public HtmlUiPageHost(Transform parent, RuntimeTextures runtime, HtmlUiServices services)
    {
        this.parent = parent;
        this.runtime = runtime;
        this.services = services;
    }

    /// <summary>Raised after the first load and every reload.</summary>
    public event Action? Loaded;

    /// <summary>The loaded page, or null when missing.</summary>
    public UiPage? Current => loaded?.Page;

    /// <summary>True once a page loaded successfully.</summary>
    public bool IsLoaded => loaded != null;

    /// <summary>Whether input is currently forwarded to the page.</summary>
    public bool InputEnabled
    {
        get => inputEnabled;
        set
        {
            if (inputEnabled == value) return;
            inputEnabled = value;
            ResetInput(value);
        }
    }

    /// <summary>Whether the page is on the screen. A hidden page stays loaded, but costs nothing and gets no input.</summary>
    public bool Visible
    {
        get => visible;
        set
        {
            if (visible == value) return;
            visible = value;
            ResetInput(value);
            // A page that comes back is shown after it is drawn, so that its old picture is never seen.
            if (value) lifeCycle.RequestDraw();
            else if (display != null) display.Visible = false;
        }
    }

    /// <summary>The language of the page, or null for the texts as they are written. A change loads the page again.</summary>
    public TranslationTable? Translation
    {
        get => translation;
        set
        {
            if (translation == value) return;
            translation = value;
            if (loaded != null) lifeCycle.RequestLoad();
        }
    }

    /// <summary>The input source feeding the page.</summary>
    public IHtmlUiInputSource InputSource
    {
        get => inputSource;
        set
        {
            inputSource = value;
            loaded?.BindInput(inputSource);
        }
    }

    /// <summary>Creates the display, requests the first load and starts watching.</summary>
    public void Start(string path, int order, int screenWidth, int screenHeight, double nowSeconds)
    {
        if (disposed) return;
        pagePath = path ?? "";
        (width, height, now) = (screenWidth, screenHeight, nowSeconds);
        services.WarnIfUnreadable();
        display = new PageDisplay(parent, order, width, height) { Visible = visible };
        lifeCycle.RequestLoad();
        if (HtmlUiHotReload.IsAllowed && services.WatchedFolder is { } folder)
        {
            hotReload = new HtmlUiHotReload(() => lifeCycle.RequestLoad());
            hotReload.Start(folder);
        }
    }

    /// <summary>Runs one frame: resize, input, decide, act.</summary>
    public void LateUpdate(int screenWidth, int screenHeight, float deltaTime, double nowSeconds)
    {
        if (disposed || display == null) return;
        (width, height, now) = (screenWidth, screenHeight, nowSeconds);
        hotReload?.Poll(now);
        if (retryLoadAt >= 0.0 && now >= retryLoadAt)
        {
            retryLoadAt = -1.0;
            lifeCycle.RequestLoad();
        }
        if (display.Resize(width, height)) loaded?.Page.SetViewport(width, height);
        if (runtime.ConsumeChanged() || !display.TargetValid) lifeCycle.RequestDraw();
        // A page that is about to be replaced gets no input and is not drawn again.
        if (lifeCycle.TakeLoad()) LoadNow();
        else if (visible && loaded != null) UpdatePage(loaded, deltaTime);
        loaded?.Reporter.Poll(loaded.Page.Diagnostics);
    }

    /// <summary>Polls input, updates the page, and draws when the lifecycle says so.</summary>
    private void UpdatePage(LoadedPage current, float deltaTime)
    {
        if (inputEnabled) current.Input.Poll(width, height, deltaTime, now);
        if (loaded != current) return; // A listener closed or replaced the page.
        bool isDirty = current.Page.Update(now);
        if (loaded == current && lifeCycle.TakeDraw(true, isDirty)) Draw();
    }

    /// <summary>Points the host at another page and requests its load.</summary>
    public void SetPage(string newPath)
    {
        pagePath = newPath ?? "";
        lifeCycle.RequestLoad();
    }

    /// <summary>Loads the configured page now, clearing a pending request.</summary>
    public void Reload()
    {
        lifeCycle.TakeLoad();
        LoadNow();
    }

    private double retryLoadAt = -1.0;

    /// <summary>Loads the configured page, keeping the old one when loading fails.</summary>
    private void LoadNow()
    {
        // A file that is being saved is gone/locked for a moment; the page stays and the load
        // retries next frame instead of being dropped until another FS event.
        if (loaded != null && loadedPath == pagePath)
        {
            try
            {
                if (!services.Loader.TryReadText(pagePath, out _))
                {
                    Debug.LogWarning(LogPrefix + "page not found: " + pagePath + "; the loaded one stays. Retrying.");
                    retryLoadAt = now + 0.5;
                    return;
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning(LogPrefix + "page locked: " + pagePath + "; the loaded one stays. Retrying.");
                retryLoadAt = now + 0.5;
                return;
            }
        }
        LoadedPage candidate;
        try
        {
            candidate = LoadedPage.Load(pagePath, services, runtime, translation, inputSource, width, height, now);
        }
        // Loading may throw any exception type from a loader or page; contain it so the host stays up (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            Debug.LogError(LogPrefix + "page load failed: " + pagePath);
            Debug.LogException(ex);
            return;
        }
        loaded?.Dispose();
        loaded = candidate;
        loadedPath = pagePath;
        // Listeners fill in the page before it is seen for the first time.
        RaiseLoaded();
        if (loaded != candidate || lifeCycle.IsLoadRequested) return; // A listener closed the page or asked for another one.
        candidate.Page.Update(now);
        Draw();
    }

    /// <summary>Draws the current page to its surface and applies visibility.</summary>
    private void Draw()
    {
        if (display == null || loaded == null) return;
        display.Draw(loaded);
        display.Visible = visible;
    }

    /// <summary>On enable the first frame is skipped (no stale presses); on disable hover clears.</summary>
    private void ResetInput(bool active)
    {
        if (active) loaded?.Input.SkipNextFrame();
        else loaded?.Input.ClearHover();
    }

    /// <summary>Forwards sorting order to the display surface.</summary>
    public void SetSortingOrder(int order) => display?.SetSortingOrder(order);

    /// <summary>Releases display, page bundle and watcher.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        hotReload?.Dispose();
        hotReload = null;
        loaded?.Dispose();
        loaded = null;
        display?.Dispose();
        display = null;
    }

    /// <summary>Raises Loaded, isolating listener exceptions from the host.</summary>
    private void RaiseLoaded()
    {
        try { Loaded?.Invoke(); }
        // A listener may throw any exception type; contain it so the host stays up (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { Debug.LogException(ex); }
    }
}
