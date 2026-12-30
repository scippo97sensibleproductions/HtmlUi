#nullable enable
using System;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// Containment for a foreign <see cref="IImageMetrics"/>: a provider that throws, returns
/// non-finite or negative sizes, or claims success with garbage is treated as "unknown size",
/// so layout and paint never crash or produce NaN geometry because of the host's image service.
/// </summary>
internal sealed class SafeImages(IImageMetrics inner) : IImageMetrics
{
    public bool TryGetSize(string address, out float width, out float height)
    {
        width = 0f;
        height = 0f;
        try
        {
            if (!inner.TryGetSize(address, out float w, out float h)) return false;
            if (!float.IsFinite(w) || !float.IsFinite(h) || w <= 0f || h <= 0f) return false;
            // Clamp absurd finite sizes to the layout limit so aspect-ratio math downstream cannot overflow to Inf.
            w = Math.Min(w, 1e7f);
            h = Math.Min(h, 1e7f);
            width = w;
            height = h;
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            // A hostile provider throwing any exception type (not just IO) is "unknown size", never a frame crash (control-flow exceptions excluded).
            return false;
        }
    }
}
