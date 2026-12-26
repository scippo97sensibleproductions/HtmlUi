#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;
using HtmlUi.Engine;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Decodes page image files once and remembers failures.</summary>
internal sealed class ImageTextures : IDisposable
{
    private const int MaxImageBytes = 64 * 1024 * 1024;

    private readonly IResourceLoader loader;
    private readonly Action<Diagnostic> report;
    /// <summary>Decoded images by URL.</summary>
    private readonly Dictionary<string, Entry> images = new(StringComparer.Ordinal);

    /// <summary>URLs already reported failed (LOAD002 once each).</summary>
    private readonly HashSet<string> failed = new(StringComparer.Ordinal);

    /// <summary>Creates the image owner over a loader and a diagnostic sink.</summary>
    public ImageTextures(IResourceLoader loader, Action<Diagnostic> report)
    {
        this.loader = loader;
        this.report = report;
    }

    /// <summary>Gets the decoded texture for a URL, or null when missing or failed.</summary>
    public Texture2D? Get(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        if (images.TryGetValue(url, out Entry? cached) && cached.Texture != null) return cached.Texture;
        if (failed.Contains(url)) return null;
        return Load(url);
    }

    /// <summary>Reports the natural size of an image URL for layout, decoding when needed.</summary>
    public bool TryGetSize(string url, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        if (string.IsNullOrEmpty(url)) return false;
        if (images.TryGetValue(url, out Entry? cached) && cached.Texture != null)
        {
            width = cached.Texture.width;
            height = cached.Texture.height;
            return width > 0f && height > 0f;
        }
        if (failed.Contains(url)) return false;
        Texture2D? tex = Load(url);
        if (tex == null) return false;
        width = tex.width;
        height = tex.height;
        return width > 0f && height > 0f;
    }

    /// <summary>Releases every decoded image.</summary>
    public void Dispose()
    {
        foreach (var entry in images.Values)
        {
            UnityObjects.Release(entry.Texture);
        }
        images.Clear();
    }

    /// <summary>Reads, size-checks and decodes one image; failures warn once by URL.</summary>
    private Texture2D? Load(string url)
    {
        if (!loader.TryReadBytes(url, out byte[]? bytes) || bytes == null || bytes.Length == 0 || bytes.Length > MaxImageBytes)
        {
            MarkFailed(url, "could not read image file");
            return null;
        }
        if (!ImageHeader.TryReadSize(bytes, out int width, out int height))
        {
            MarkFailed(url, "only PNG and JPEG images work");
            return null;
        }
        if (Math.Max(width, height) > Math.Min(SystemInfo.maxTextureSize, 16384))
        {
            MarkFailed(url, "image is larger than the graphics card can hold");
            return null;
        }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "HtmlUiImage" };
        if (!ImageConversion.LoadImage(tex, bytes, true))
        {
            UnityObjects.Release(tex);
            MarkFailed(url, "could not decode image file");
            return null;
        }
        images[url] = new Entry { Texture = tex };
        return tex;
    }

    /// <summary>Reports LOAD002 for a URL once.</summary>
    private void MarkFailed(string url, string message)
    {
        if (!failed.Add(url)) return;
        report?.Invoke(new Diagnostic
        {
            Severity = DiagnosticSeverity.Warning,
            Code = "LOAD002",
            Message = message + ": " + url,
            Hint = "Check the path and that the file is a valid image.",
            Source = url,
            Line = 0,
            Column = 0,
        });
    }

    /// <summary>One decoded image.</summary>
    private sealed class Entry
    {
        /// <summary>The decoded texture.</summary>
        public required Texture2D Texture { get; init; }
    }
}
