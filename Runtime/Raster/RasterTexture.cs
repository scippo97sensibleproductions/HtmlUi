#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Raster;

/// <summary>One batch texture: 1-channel (glyph coverage) or 4-channel straight-alpha RGBA, row 0 = top.</summary>
public readonly struct RasterTexture : IEquatable<RasterTexture>
{
    /// <summary>Texel bytes, row 0 at the top.</summary>
    public IReadOnlyList<byte> Data { get; }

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
    public static RasterTexture Coverage(byte[] data, int width, int height)
        => new RasterTexture(data, width, height, 1, false, false);

    /// <summary>True when the texture can be sampled.</summary>
    public bool IsValid => Data != null && Width > 0 && Height > 0 && (Channels == 1 || Channels == 4);

    /// <summary>Field-wise equality; texels compare by identity (the buffer is shared, never copied).</summary>
    public bool Equals(RasterTexture other)
        => ReferenceEquals(Data, other.Data) && Width == other.Width && Height == other.Height
        && Channels == other.Channels && Repeat == other.Repeat && Pixelated == other.Pixelated;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is RasterTexture other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(Data, Width, Height, Channels, Repeat, Pixelated);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(RasterTexture left, RasterTexture right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(RasterTexture left, RasterTexture right) => !left.Equals(right);
}
