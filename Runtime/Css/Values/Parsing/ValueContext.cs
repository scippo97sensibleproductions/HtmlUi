#nullable enable
namespace HtmlUi.Css;

/// <summary>Resolution inputs for relative units and currentColor so value parsers stay pure and testable.</summary>
internal readonly struct ValueContext
{
    /// <summary>em basis: this element's font size in px.</summary>
    public float FontSize { get; }

    /// <summary>rem basis: the root element's font size in px.</summary>
    public float RootFontSize { get; }

    /// <summary>vw basis: viewport width in CSS px.</summary>
    public float ViewportWidth { get; }

    /// <summary>vh basis: viewport height in CSS px.</summary>
    public float ViewportHeight { get; }

    /// <summary>currentColor of the element being resolved.</summary>
    public Color4 CurrentColor { get; }

    /// <summary>Builds the context of one element.</summary>
    public ValueContext(float fontSize, float rootFontSize, float viewportWidth, float viewportHeight, Color4 currentColor)
    {
        FontSize = fontSize;
        RootFontSize = rootFontSize;
        ViewportWidth = viewportWidth;
        ViewportHeight = viewportHeight;
        CurrentColor = currentColor;
    }
}
