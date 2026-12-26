#nullable enable
namespace HtmlUi.Raster;

/// <summary>One batch texture: 1-channel (glyph coverage) or 4-channel straight-alpha RGBA, row 0 = top.</summary>
public readonly struct RasterTexture
{
    /// <summary>Texel bytes, row 0 at the top.</summary>
    public byte[] Data { get; }

    /// <summary>Width in texels.</summary>
    public int Width { get; }

    /// <summary>Height in texels.</summary>
    public int Height { get; }

    /// <summary>1 (coverage) or 4 (RGBA).</summary>
    public int Channels { get; }

    /// <summary>True to tile UVs outside 0..1.</summary>
    public bool Repeat { get; }

    /// <summary>True for nearest sampling.</summary>
    public bool Pixelated { get; }

    /// <summary>Builds a texture record (validity checked by <see cref="IsValid"/>).</summary>
    public RasterTexture(byte[] data, int width, int height, int channels, bool repeat, bool pixelated)
    {
        Data = data;
        Width = width;
        Height = height;
        Channels = channels;
        Repeat = repeat;
        Pixelated = pixelated;
    }

    /// <summary>Builds a 4-channel RGBA texture.</summary>
    public static RasterTexture Rgba(byte[] data, int width, int height, bool repeat = false, bool pixelated = false)
        => new RasterTexture(data, width, height, 4, repeat, pixelated);

    /// <summary>Builds a 1-channel glyph coverage texture.</summary>
    public static RasterTexture Single(byte[] data, int width, int height)
        => new RasterTexture(data, width, height, 1, false, false);

    /// <summary>True when the texture can be sampled.</summary>
    public bool IsValid => Data != null && Width > 0 && Height > 0 && (Channels == 1 || Channels == 4);
}
