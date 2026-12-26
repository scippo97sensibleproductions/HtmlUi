#nullable enable

namespace HtmlUi.Css;

/// <summary>sRGB colour with non-premultiplied alpha, the currency between CSS, layout and paint.</summary>
public readonly record struct Color4(float R, float G, float B, float A)
{
    /// <summary>Fully transparent black.</summary>
    public static Color4 Transparent => new(0f, 0f, 0f, 0f);

    /// <summary>Opaque black, the initial text colour.</summary>
    public static Color4 Black => new(0f, 0f, 0f, 1f);

    /// <summary>Opaque white.</summary>
    public static Color4 White => new(1f, 1f, 1f, 1f);

    /// <summary>Reads the low three bytes of an 0xRRGGBB value as opaque sRGB.</summary>
    public static Color4 FromHex(int rgb)
        => new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

    /// <summary>Returns the same colour with a different alpha, for opacity multiplication.</summary>
    public Color4 WithAlpha(float alpha) => this with { A = alpha };
}
