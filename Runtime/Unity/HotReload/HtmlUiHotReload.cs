#nullable enable
using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Watches the UI folder in the Editor and debug builds and asks for a reload after edits settle.</summary>
internal sealed class HtmlUiHotReload : IDisposable
{
    private const double RetrySeconds = 1.0;
    private const string LogPrefix = "[HtmlUi] ";

    private readonly Action reload;

    /// <summary>Waits for edits to settle before firing once.</summary>
    private readonly ChangeDebounce debounce = new();
    private FileSystemWatcher? watcher;
    private long changes;
    private long firedCounter;
    private double nextRetryAt;
    private int broken;
    private bool warned;
    private bool disposed;
    private bool failed;

    /// <summary>Creates a watcher that invokes reload on the main thread after file changes.</summary>
    public HtmlUiHotReload(Action reload)
    {
        this.reload = reload;
    }

    /// <summary>True when watching is allowed: Editor or debug builds only.</summary>
    public static bool IsAllowed => Application.isEditor || Debug.isDebugBuild;

    /// <summary>Starts watching a folder; a missing folder is retried once a second.</summary>
    public void Start(string folder)
    {
        FolderPath = folder ?? "";
        nextRetryAt = 0.0;
        failed = false;
        warned = false;
        TryAttachFolder();
    }

    /// <summary>The folder being watched, or empty when not started.</summary>
    public string FolderPath { get; private set; } = "";

    /// <summary>Polls the debounced counter; call every frame on the main thread.</summary>
    public void Poll(double nowSeconds)
    {
        if (disposed || !IsAllowed) return;
        if (Interlocked.Exchange(ref broken, 0) != 0) Stop();
        if (!failed && watcher == null && nowSeconds >= nextRetryAt)
        {
            nextRetryAt = nowSeconds + RetrySeconds;
            TryAttachFolder();
        }
        long counter = Volatile.Read(ref changes);
        if (counter == firedCounter) return;
        if (debounce.Poll(counter, nowSeconds))
        {
            firedCounter = counter;
            debounce.Reset(counter);
            reload();
        }
    }

    /// <summary>Stops watching and releases the watcher.</summary>
    public void Stop()
    {
        if (watcher == null) return;
        watcher.EnableRaisingEvents = false;
        watcher.Changed -= OnFileEvent;
        watcher.Created -= OnFileEvent;
        watcher.Renamed -= OnFileEvent;
        watcher.Deleted -= OnFileEvent;
        watcher.Error -= OnErrorEvent;
        watcher.Dispose();
        watcher = null;
    }

    /// <summary>Stops watching.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Stop();
    }

    /// <summary>Attaches a watcher recursively; failures warn once and stop watching.</summary>
    private void TryAttachFolder()
    {
        if (disposed || string.IsNullOrEmpty(FolderPath)) return;
        if (!Directory.Exists(FolderPath)) return;
        try
        {
            var candidate = new FileSystemWatcher(FolderPath)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            };
            candidate.Changed += OnFileEvent;
            candidate.Created += OnFileEvent;
            candidate.Renamed += OnFileEvent;
            candidate.Deleted += OnFileEvent;
            candidate.Error += OnErrorEvent;
            watcher = candidate;
            candidate.EnableRaisingEvents = true;
        }
        // Watching may throw any exception type from the OS; contain it and report once (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            if (!warned) Debug.LogWarning(LogPrefix + "watch skipped: " + ex.Message);
            warned = true;
            failed = true;
            Stop();
        }
    }

    /// <summary>Counts watched-extension changes from the watcher thread (atomic).</summary>
    private void OnFileEvent(object sender, FileSystemEventArgs args)
    {
        if (args == null || string.IsNullOrEmpty(args.FullPath)) return;
        if (!IsWatchedExtension(Path.GetExtension(args.FullPath))) return;
        Interlocked.Increment(ref changes);
    }

    /// <summary>Too many changes at once, or the folder is gone. Poll starts a new watcher and loads the page again.</summary>
    private void OnErrorEvent(object sender, ErrorEventArgs args)
    {
        Interlocked.Exchange(ref broken, 1);
        Interlocked.Increment(ref changes);
    }

    /// <summary>Page-relevant extensions (html/css/images/fonts).</summary>
    internal static bool IsWatchedExtension(string ext)
    {
        if (string.IsNullOrEmpty(ext)) return false;
        return ext.Equals(".html", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".htm", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".css", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".png", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".ttf", StringComparison.OrdinalIgnoreCase);
    }
}
