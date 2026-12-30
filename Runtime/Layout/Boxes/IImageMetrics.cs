#nullable enable
namespace HtmlUi.Layout;

/// <summary>Intrinsic image sizes for layout; paint re-reads the same service for pixel data.</summary>
public interface IImageMetrics
{
    /// <summary>Reports the natural size of an image at this address, or false when unknown.</summary>
    bool TryGetSize(string address, out float width, out float height);
}
