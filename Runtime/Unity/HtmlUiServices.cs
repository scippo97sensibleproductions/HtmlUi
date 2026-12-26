#nullable enable
using System.IO;
using HtmlUi.Engine;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>What pages need from the computer. Replace single parts, for example new HtmlUiServices { Clipboard = mine }.</summary>
public sealed class HtmlUiServices
{
    private readonly IResourceLoader? loader;
    private FolderLoader? files;

    /// <summary>Made when it is needed, because a game with a loader of its own may run where there is no such folder.</summary>
    private FolderLoader Files => files ??= new(Path.Combine(Application.streamingAssetsPath, "ui"), static message => Debug.LogWarning("[HtmlUi] " + message));

    /// <summary>
    /// Reads pages, stylesheets, fonts and pictures; StreamingAssets/ui by default. Android and the web cannot read that
    /// folder as files, so a game for them supplies a loader of its own.
    /// </summary>
    public IResourceLoader Loader { get => loader ?? Files; init => loader = value; }

    /// <summary>Fonts installed on the computer, for local(...) and pages without a font of their own.</summary>
    public ILocalFonts Fonts { get; init; } = SystemFonts.Shared;

    /// <summary>Keyboard for text editing (real device by default).</summary>
    public IHtmlUiKeyboard Keyboard { get; init; } = new DeviceKeyboard();

    /// <summary>System clipboard for copy/paste.</summary>
    public IHtmlUiClipboard Clipboard { get; init; } = new SystemClipboard();

    /// <summary>The folder to watch for changes, or null when pages come from somewhere else.</summary>
    internal string? WatchedFolder => loader == null ? Files.Root : null;

    /// <summary>Explains why no page appears where files cannot be read.</summary>
    internal void WarnIfUnreadable()
    {
        if (loader == null && Application.platform is (RuntimePlatform.Android or RuntimePlatform.WebGLPlayer))
            Debug.LogError("[HtmlUi] StreamingAssets are not files on " + Application.platform + ". Set HtmlUiView.Services to new HtmlUiServices { Loader = ... }.");
    }
}
