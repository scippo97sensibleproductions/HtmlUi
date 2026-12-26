#nullable enable
using HtmlUi.Layout;
using HtmlUi.Text;

namespace HtmlUi.Paint;

/// <summary>Everything paint needs besides the box tree: atlas, baked cache, image metrics, the CSS-to-device scale and the screen.</summary>
public sealed class PaintContext
{
    /// <summary>Glyph atlas for text.</summary>
    public GlyphAtlas? Atlas { get; set; }

    /// <summary>Baked gradient/mask cache.</summary>
    public BakedTextureCache? Baked { get; set; }

    /// <summary>Natural image sizes.</summary>
    public IImageMetrics? Images { get; set; }

    /// <summary>Device px per CSS px.</summary>
    public float Scale { get; set; }

    /// <summary>Size of the screen in CSS px, which the background of the page fills. 0: every box paints only its own background.</summary>
    public float ViewportWidth { get; set; }

    /// <summary>Viewport height in CSS px.</summary>
    public float ViewportHeight { get; set; }
}
