#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Raster;

namespace HtmlUi.Cli;

/// <summary>Decodes each PNG once through the folder loader so layout and paint share the pixels.</summary>
internal sealed class FolderImages : IImageMetrics
{
    private const int MaxImages = 4096;

    private readonly IResourceLoader loader;
    private readonly Dictionary<string, RasterImage> images = new Dictionary<string, RasterImage>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Wraps the loader that supplies the image bytes.</summary>
    public FolderImages(IResourceLoader loader)
    {
        this.loader = loader;
    }

    /// <summary>Reports the decoded size, decoding on first use and remembering failures.</summary>
    public bool TryGetSize(string url, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        RasterImage? image = Get(url);
        if (image == null) return false;
        width = image.Width;
        height = image.Height;
        return true;
    }

    /// <summary>Returns the decoded image for a path, or null when it is missing or damaged.</summary>
    public RasterImage? Get(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        if (images.TryGetValue(url, out RasterImage? cached)) return cached;
        if (failed.Contains(url)) return null;
        RasterImage? decoded = null;
        try
        {
            if (loader.TryReadBytes(url, out byte[]? bytes) && bytes != null) decoded = PngReader.Decode(bytes);
        }
        catch (Exception ex) when (ex is InvalidDataException || ex is NotSupportedException || ex is ArgumentException)
        {
            decoded = null;
        }
        if (decoded == null)
        {
            if (failed.Count < MaxImages) failed.Add(url);
            return null;
        }
        if (images.Count < MaxImages) images[url] = decoded;
        return decoded;
    }
}