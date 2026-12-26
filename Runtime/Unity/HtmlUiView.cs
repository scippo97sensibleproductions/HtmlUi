#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using HtmlUi.Dom;
using HtmlUi.Engine;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Serialized page settings and Unity messages for one HtmlUiView.</summary>
[DisallowMultipleComponent]
public sealed class HtmlUiView : MonoBehaviour
{
    [SerializeField] private string page = "index.html";
    [SerializeField] private int sortingOrder;
    [SerializeField] private bool inputEnabled = true;
    [SerializeField] private bool visible = true;

    /// <summary>Textures registered by game code (runtime:name).</summary>
    private readonly RuntimeTextures runtime = new();

    private HtmlUiPageHost? host;
    /// <summary>Input feeding the page (raw devices by default).</summary>
    private IHtmlUiInputSource inputSource = new DeviceInputSource();
    private TranslationTable? translation;
    private HtmlUiServices? services;
    private bool isRestartPending;

    /// <summary>Raised after the first load and every reload; Current is already set.</summary>
    public event Action<HtmlUiView>? Loaded;

    /// <summary>The HTML file under StreamingAssets/ui.</summary>
    public string Page
    {
        get => page;
        set
        {
            page = string.IsNullOrEmpty(value) ? "index.html" : value;
            host?.SetPage(page);
        }
    }

    /// <summary>Overlay sorting order; higher draws in front.</summary>
    public int SortingOrder
    {
        get => sortingOrder;
        set
        {
            sortingOrder = value;
            host?.SetSortingOrder(value);
        }
    }

    /// <summary>When false, no input is read and hover clears at once.</summary>
    public bool InputEnabled
    {
        get => inputEnabled;
        set
        {
            if (inputEnabled == value) return;
            inputEnabled = value;
            if (host != null) host.InputEnabled = value;
        }
    }

    /// <summary>
    /// When false, the page is not on the screen and gets no input, but stays loaded, so that it opens at once.
    /// Use it for menus that open over the game.
    /// </summary>
    public bool Visible
    {
        get => visible;
        set
        {
            if (visible == value) return;
            visible = value;
            if (host != null) host.Visible = value;
        }
    }

    /// <summary>
    /// The language of the page, or null for the texts as they are written in the HTML.
    /// Setting another one loads the page again and raises Loaded.
    /// </summary>
    public TranslationTable? Translation
    {
        get => translation;
        set
        {
            translation = value;
            if (host != null) host.Translation = value;
        }
    }

    /// <summary>The loaded page, or null before the first load.</summary>
    public UiPage? Current => host?.Current;

    /// <summary>True once the first load finished, including for late subscribers.</summary>
    public bool IsLoaded => host != null && host.IsLoaded;

    /// <summary>The input source feeding the page: the mouse, keyboard and gamepad unless the game sets its own. Null goes back to those.</summary>
    [AllowNull]
    public IHtmlUiInputSource InputSource
    {
        get => inputSource;
        set
        {
            inputSource = value ?? new DeviceInputSource();
            if (host != null) host.InputSource = inputSource;
        }
    }

    /// <summary>File loader, fonts, keyboard and clipboard. Setting others starts the page again with them in the next frame.</summary>
    public HtmlUiServices Services
    {
        get => services ??= new HtmlUiServices();
        set
        {
            services = value ?? throw new ArgumentNullException(nameof(value));
            isRestartPending = host != null;
        }
    }

    /// <summary>Registers a texture for runtime:name URLs, for video or dynamic images.</summary>
    public void RegisterTexture(string name, Texture texture) => RegisterTexture(name, texture, false);

    /// <summary>Registers a texture; everyFrame true redraws each frame, e.g. for video.</summary>
    public void RegisterTexture(string name, Texture texture, bool everyFrame)
    {
        bool sizeChanged = runtime.Register(name, texture, everyFrame);
        if (sizeChanged && host?.Current?.Document != null)
            host.Current.Document.Invalidate(DirtyFlags.Layout);
    }

    /// <summary>Marks a runtime texture changed so the next frame redraws.</summary>
    public void MarkTextureChanged(string name) => runtime.MarkChanged(name);

    /// <summary>Removes a runtime texture registration, for textures that are gone.</summary>
    public void UnregisterTexture(string name)
    {
        bool had = runtime.Unregister(name);
        if (had && host?.Current?.Document != null)
            host.Current.Document.Invalidate(DirtyFlags.Layout);
    }

    /// <summary>Reloads the current page from disk and raises Loaded again.</summary>
    public void Reload()
    {
        if (host != null) host.Reload();
    }

    /// <summary>Builds the host with the current serialized settings and starts it.</summary>
    private void OnEnable()
    {
        isRestartPending = false;
        host = new HtmlUiPageHost(transform, runtime, Services);
        host.Loaded += OnHostLoaded;
        host.InputSource = inputSource;
        host.Translation = translation;
        host.InputEnabled = inputEnabled;
        host.Visible = visible;
        host.Start(Page, sortingOrder, ScreenSize.Width(), ScreenSize.Height(), Time.unscaledTimeAsDouble);
    }

    /// <summary>Disposes the host and its page.</summary>
    private void OnDisable()
    {
        if (host == null) return;
        host.Loaded -= OnHostLoaded;
        host.Dispose();
        host = null;
    }

    /// <summary>Restarts on a Services change, then updates the host.</summary>
    private void LateUpdate()
    {
        if (isRestartPending)
        {
            OnDisable();
            OnEnable();
        }
        if (host == null) return;
        host.LateUpdate(ScreenSize.Width(), ScreenSize.Height(), Time.unscaledDeltaTime, Time.unscaledTimeAsDouble);
    }

    /// <summary>Forwards host loads to <see cref="Loaded"/>.</summary>
    private void OnHostLoaded() => Loaded?.Invoke(this);
}
