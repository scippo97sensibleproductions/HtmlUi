#nullable enable
namespace HtmlUi.Css;

/// <summary>
/// One mask layer. Only a single gradient mask is supported: it cuts the background colour and gradient
/// layers. Picture masks and several masks are refused with a diagnostic instead of silently ignored.
/// </summary>
public sealed record MaskLayer
{
    /// <summary>The mask image; in practice always a gradient.</summary>
    public CssImage? Image { get; init; }
}
