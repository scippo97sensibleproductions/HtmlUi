#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// One quad for the emitter. The local rect is in element space; the shader centre and half size
/// derive from the rect unless Box is set, in which case LX/LY are still relative to that box.
/// Inner carries the four mode-specific fields (border widths or the hole/inner rect).
/// </summary>
internal struct QuadShape
{
    /// <summary>Local rect origin and size in CSS px.</summary>
    public float X;
    public float Y;
    public float W;
    public float H;

    /// <summary>Optional shader box: centre coordinates and half sizes in CSS px; zero derives from the rect.</summary>
    public float BoxCx;
    public float BoxCy;
    public float BoxHx;
    public float BoxHy;

    /// <summary>Corner radii in CSS px.</summary>
    public Corners<float> Radii;

    /// <summary>Mode-specific inner fields: border widths, or hole offset and half sizes for shadows.</summary>
    public Edges<float> Inner;

    /// <summary>Shader branch.</summary>
    public PaintMode Mode;

    /// <summary>Straight sRGB colour; Texture mode multiplies the texel.</summary>
    public Color4 Color;

    /// <summary>Gaussian sigma in CSS px for the shadow modes.</summary>
    public float Sigma;

    /// <summary>Batch texture.</summary>
    public TextureRef Texture;

    /// <summary>UV range mapped across the rect.</summary>
    public float U0;
    public float V0;
    public float U1;
    public float V1;
}
