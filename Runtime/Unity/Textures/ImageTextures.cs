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

    /// <summary>Byte budget per decoded image: 64M pixels = 256 MB RGBA worst case.</summary>
    private const long MaxPixels = 64L * 1024 * 1024;

    private readonly IResourceLoader loader;
    private readonly Action<Diagnostic> report;
    /// <summary>Decoded images by address.</summary>
    private readonly Dictionary<string, Entry> images = new(StringComparer.Ordinal);

    /// <summary>URLs already reported failed (LOAD002 once each).</summary>
    private readonly HashSet<string> failed = new(StringComparer.Ordinal);

    /// <summary>Creates the image owner over a loader and a diagnostic sink.</summary>
    public ImageTextures(IResourceLoader loader, Action<Diagnostic> report)
    {
        this.loader = loader;
        this.report = report;
    }

    /// <summary>Gets the decoded texture for a address, or null when missing or failed.</summary>
    public Texture2D? Get(string address)
    {
        if (string.IsNullOrEmpty(address)) return null;
        if (images.TryGetValue(address, out Entry? cached) && cached.Texture != null) return cached.Texture;
        if (failed.Contains(address)) return null;
        return Load(address);
    }

    /// <summary>Reports the natural size of an image address for layout, decoding when needed.</summary>
    public bool TryGetSize(string address, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        if (string.IsNullOrEmpty(address)) return false;
        if (images.TryGetValue(address, out Entry? cached) && cached.Texture != null)
        {
            width = cached.Texture.width;
            height = cached.Texture.height;
            return width > 0f && height > 0f;
        }
        if (failed.Contains(address)) return false;
        Texture2D? tex = Load(address);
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

    /// <summary>True when the bytes start like markup or text rather than a picture header.</summary>
    private static bool LooksLikeText(byte[] bytes)
    {
        int i = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        while (i < bytes.Length && (bytes[i] == (byte)' ' || bytes[i] == (byte)'\t' || bytes[i] == (byte)'\r' || bytes[i] == (byte)'\n')) i++;
        return i < bytes.Length && bytes[i] == (byte)'<';
    }

    /// <summary>True for http(s) URLs, which are never fetched.</summary>
    private static bool IsRemote(string address)
        => address.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || address.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads, size-checks and decodes one image; failures warn once by address.</summary>
    private Texture2D? Load(string address)
    {
        if (IsRemote(address))
        {
            MarkFailedCode(address, "LOAD003", "images from the web are not loaded", "save the file next to the page");
            return null;
        }
        if (!loader.TryReadBytes(address, out byte[]? bytes) || bytes == null || bytes.Length == 0 || bytes.Length > MaxImageBytes)
        {
            MarkFailed(address, "could not read image file");
            return null;
        }
        if (!ImageHeader.TryReadSize(bytes, out int width, out int height))
        {
            // Text where a picture was expected almost always means the address resolved to the wrong file
            // (the page itself, a stylesheet); say so instead of blaming the format.
            if (LooksLikeText(bytes)) MarkFailedCode(address, "LOAD002", "not a picture (the file is text or HTML)", "check the address: it may resolve to the page or a stylesheet instead of an image");
            else MarkFailed(address, "only PNG and JPEG images work");
            return null;
        }
        long pixels = (long)width * height;
        if (Math.Max(width, height) > Math.Min(SystemInfo.maxTextureSize, 16384) || pixels > MaxPixels)
        {
            MarkFailed(address, "image is larger than the graphics card can hold");
            return null;
        }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "HtmlUiImage", wrapMode = TextureWrapMode.Clamp };
        if (!ImageConversion.LoadImage(tex, bytes, true))
        {
            UnityObjects.Release(tex);
            MarkFailed(address, "could not decode image file");
            return null;
        }
        images[address] = new Entry { Texture = tex };
        return tex;
    }

    /// <summary>Reports LOAD002 for a address once.</summary>
    private void MarkFailed(string address, string message) => MarkFailedCode(address, "LOAD002", message, "Check the path and that the file is a valid image.");

    /// <summary>Reports a coded failure for a address once.</summary>
    private void MarkFailedCode(string address, string code, string message, string hint)
    {
        if (!failed.Add(address)) return;
        report?.Invoke(new Diagnostic
        {
            Severity = DiagnosticSeverity.Warning,
            Code = code,
            Message = message + ": " + address,
            Hint = hint,
            Source = address,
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
