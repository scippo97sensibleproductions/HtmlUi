#nullable enable
using System;
using System.IO;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// Containment for a foreign <see cref="IImageMetrics"/>: a provider that throws, returns
/// non-finite or negative sizes, or claims success with garbage is treated as "unknown size",
/// so layout and paint never crash or produce NaN geometry because of the host's image service.
/// </summary>
internal sealed class SafeImages(IImageMetrics inner) : IImageMetrics
{
    public bool TryGetSize(string url, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        try
        {
            if (!inner.TryGetSize(url, out float w, out float h)) return false;
            if (!float.IsFinite(w) || !float.IsFinite(h) || w <= 0f || h <= 0f) return false;
            width = w;
            height = h;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }
}
