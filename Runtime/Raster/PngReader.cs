#nullable enable
using System;
using System.IO;
using System.IO.Compression;

namespace HtmlUi.Raster;

/// <summary>Decodes 8-bit non-interlaced PNGs (grey, grey+alpha, RGB, RGBA, palette with tRNS) to RGBA.</summary>
public static class PngReader
{
    /// <summary>Loads a PNG file.</summary>
    public static RasterImage Load(string path)
    {
        return Decode(File.ReadAllBytes(path));
    }

    /// <summary>Decodes PNG bytes; unsupported feature sets raise NotSupportedException, bad bytes raise InvalidDataException.</summary>
    public static RasterImage Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        try
        {
            return DecodeCore(bytes);
        }
        catch (InvalidDataException) { throw; }
        catch (NotSupportedException) { throw; }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is OverflowException || ex is IndexOutOfRangeException)
        {
            throw new InvalidDataException("Invalid PNG data.", ex);
        }
    }

    /// <summary>Inflates IDAT, unfilters and expands rows; callers only see InvalidData/NotSupported.</summary>
    private static RasterImage DecodeCore(byte[] bytes)
    {
        var header = PngChunks.Read(bytes);
        int channels = header.ColorType switch
        {
            0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4,
            _ => throw new NotSupportedException("Unsupported PNG colour type.")
        };
        if (header.ColorType == 3 && header.Palette == null)
            throw new InvalidDataException("Palette image without PLTE.");

        long strideLong = (long)header.Width * channels;
        long expectedLong = (strideLong + 1) * header.Height;
        if (strideLong > int.MaxValue || expectedLong > int.MaxValue)
            throw new NotSupportedException("PNG image too large.");
        int stride = (int)strideLong;
        int expected = (int)expectedLong;

        byte[] raw = new byte[expected];
        using (var zs = new ZLibStream(new MemoryStream(header.ImageData), CompressionMode.Decompress))
        {
            int offset = 0;
            while (offset < expected)
            {
                int read = zs.Read(raw, offset, expected - offset);
                if (read <= 0) break;
                offset += read;
            }
            if (offset < expected)
                throw new InvalidDataException("Truncated PNG image data.");
        }

        var image = new RasterImage(header.Width, header.Height);
        byte[] prev = new byte[stride];
        byte[] recon = new byte[stride];
        int src = 0;
        for (int y = 0; y < header.Height; y++)
        {
            int filter = raw[src++];
            ReadOnlySpan<byte> line = raw.AsSpan(src, stride);
            src += stride;
            PngFilter.Unfilter(line, prev, channels, filter, recon);
            PngPixels.ExpandRow(recon, header.ColorType, channels, header.Palette, header.Transparency,
                ((byte[])image.Rgba).AsSpan(y * header.Width * 4, header.Width * 4));
            Array.Copy(recon, prev, stride);
        }
        return image;
    }
}
