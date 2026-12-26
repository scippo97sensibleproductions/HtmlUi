#nullable enable
using System;
using System.Buffers.Binary;
using System.IO;

namespace HtmlUi.Raster;

/// <summary>Walks PNG chunks, validating lengths and the IHDR feature set so callers only see sane images.</summary>
internal static class PngChunks
{
    public const int MaxSide = 16384;

    /// <summary>256 MB once unpacked; a small file can claim far more.</summary>
    private const long MaxPixels = 64L * 1024 * 1024;

    public sealed class Header
    {
        public int Width;
        public int Height;
        public int ColorType;
        public byte[]? Palette;
        public byte[]? Transparency;
        public byte[] ImageData = [];
    }

    /// <summary>Walks chunks until IEND, collecting IHDR/PLTE/tRNS/IDAT; anything else is skipped.</summary>
    public static Header Read(byte[] bytes)
    {
        Span<byte> sig = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (bytes == null || bytes.Length < 8 || !bytes.AsSpan(0, 8).SequenceEqual(sig))
            throw new InvalidDataException("Not a PNG file.");

        var header = new Header();
        using var idat = new MemoryStream();
        bool seenIhdr = false;
        int pos = 8;
        while (true)
        {
            if (pos + 8 > bytes.Length)
                throw new InvalidDataException("Truncated PNG.");
            uint lenU = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos, 4));
            string type = System.Text.Encoding.ASCII.GetString(bytes, pos + 4, 4);
            if (lenU > int.MaxValue)
                throw new InvalidDataException("Chunk too large.");
            int len = (int)lenU;
            if ((long)pos + 12 + len > bytes.Length)
                throw new InvalidDataException("Truncated PNG chunk.");
            ReadOnlySpan<byte> data = bytes.AsSpan(pos + 8, len);

            if (type == "IHDR")
            {
                if (len != 13 || seenIhdr) throw new InvalidDataException("Bad IHDR.");
                header.Width = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(0, 4));
                header.Height = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4, 4));
                int bitDepth = data[8];
                header.ColorType = data[9];
                int compression = data[10];
                int filterMethod = data[11];
                int interlace = data[12];
                if (header.Width <= 0 || header.Height <= 0)
                    throw new InvalidDataException("Bad PNG dimensions.");
                if (header.Width > MaxSide || header.Height > MaxSide)
                    throw new NotSupportedException("PNG side over 16384 px.");
                if ((long)header.Width * header.Height > MaxPixels)
                    throw new NotSupportedException("PNG over 64 million pixels.");
                if (bitDepth != 8) throw new NotSupportedException("Only 8-bit PNGs are supported.");
                if (compression != 0 || filterMethod != 0) throw new NotSupportedException("Unsupported PNG method.");
                if (interlace != 0) throw new NotSupportedException("Interlaced PNGs are not supported.");
                if (!(header.ColorType == 0 || header.ColorType == 2 || header.ColorType == 3 ||
                      header.ColorType == 4 || header.ColorType == 6))
                    throw new NotSupportedException("Unsupported PNG colour type.");
                seenIhdr = true;
            }
            else if (type == "PLTE")
            {
                header.Palette = data.ToArray();
            }
            else if (type == "tRNS")
            {
                header.Transparency = data.ToArray();
            }
            else if (type == "IDAT")
            {
                idat.Write(data);
            }
            else if (type == "IEND")
            {
                break;
            }

            pos += 12 + len;
        }
        if (!seenIhdr) throw new InvalidDataException("Missing IHDR.");
        header.ImageData = idat.ToArray();
        return header;
    }
}
