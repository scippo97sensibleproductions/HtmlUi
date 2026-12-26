#nullable enable
using System;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>Everything layout needs besides the document: fonts, images and the viewport.</summary>
public sealed class LayoutContext
{
    /// <summary>Registered fonts; null means no text can be shaped.</summary>
    public FontLibrary? Fonts { get; set; }

    /// <summary>Natural image sizes by resolved address.</summary>
    public IImageMetrics? Images { get; set; }

    /// <summary>Turns the src of an image, which is relative to the page, into the address the image is known by.</summary>
    public Func<string, string> ResolveUrl { get; set; } = address => address;

    /// <summary>Layout viewport width in CSS px.</summary>
    public float ViewportWidth { get; set; }

    /// <summary>Layout viewport height in CSS px.</summary>
    public float ViewportHeight { get; set; }
}
