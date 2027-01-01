#nullable enable

namespace HtmlUi.Css;

/// <summary>Which colour operation a <see cref="CssFilterOperation"/> performs.</summary>
public enum FilterKind
{
    /// <summary>brightness(amount): multiply the channels.</summary>
    Brightness,

    /// <summary>contrast(amount): scale around mid-grey.</summary>
    Contrast,

    /// <summary>grayscale(amount): blend toward the luminance.</summary>
    Grayscale,

    /// <summary>saturate(amount): scale the distance from the luminance.</summary>
    Saturate,

    /// <summary>invert(amount): blend toward the inverse.</summary>
    Invert,

    /// <summary>opacity(amount): multiply the alpha.</summary>
    Opacity,

    /// <summary>sepia(amount): blend toward the sepia matrix.</summary>
    Sepia,

    /// <summary>blur(radius px): box blur of the layer; handled by the rasterizer, not the colour matrix.</summary>
    Blur,
}
