using HtmlUi.Layout;

namespace HtmlUi.Tests.Engine;

/// <summary>For pages without images.</summary>
internal sealed class NoImages : IImageMetrics
{
    /// <summary>Try get size.</summary>
    public bool TryGetSize(string url, out float width, out float height)
    {
        (width, height) = (0f, 0f);
        return false;
    }
}
