#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>
/// A box above the page that belongs next to another box, its anchor. Layout gives it a size. Its place follows scrolling
/// and transforms of the anchor, so it is decided when the paint order is built. Positions are in page px.
/// </summary>
public sealed class TopLayerBox(LayoutBox box, LayoutBox anchor, float viewportWidth, float viewportHeight)
{
    /// <summary>The box above the page.</summary>
    public LayoutBox Box => box;

    /// <summary>The box it belongs to.</summary>
    public LayoutBox Anchor => anchor;

    /// <summary>Width of the page.</summary>
    public float ViewportWidth => viewportWidth;

    /// <summary>Height of the page.</summary>
    public float ViewportHeight => viewportHeight;

    /// <summary>The height the content and the style ask for, whatever room there is.</summary>
    public float NaturalHeight { get; } = box.Height;

    /// <summary>Puts the box somewhere, lower than its natural height when there is less room; the content then scrolls.</summary>
    public void Place(float x, float y, float height)
    {
        (box.X, box.Y, box.Height) = (x, y, height);
        float view = Math.Max(0f, height - box.Border.Top - box.Border.Bottom);
        box.ScrollY = Math.Clamp(box.ScrollY, 0f, Math.Max(0f, box.ScrollHeight - view));
    }
}
