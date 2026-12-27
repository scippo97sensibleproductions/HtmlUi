#nullable enable
using System;
using System.Buffers.Binary;

namespace HtmlUi.Engine;

/// <summary>Reads the size of a picture from the start of its file, so that a huge one can be refused before it is unpacked.</summary>
public static class ImageHeader
{
    /// <summary>The 8-byte PNG magic.</summary>
    private static ReadOnlySpan<byte> PngSignature => [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>False when the data is neither PNG nor JPEG, or damaged.</summary>
    public static bool TryReadSize(ReadOnlySpan<byte> file, out int width, out int height)
    {
        (width, height) = (0, 0);
        bool isRead = file.StartsWith(PngSignature) ? TryReadPng(file, out width, out height)
            : file.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8]) && TryReadJpeg(file[2..], out width, out height);
        return isRead && width > 0 && height > 0;
    }

    /// <summary>Width/height are big-endian ints right after the signature and IHDR length.</summary>
    private static bool TryReadPng(ReadOnlySpan<byte> file, out int width, out int height)
    {
        (width, height) = (0, 0);
        if (file.Length < 24) return false;
        if (!file[12..16].SequenceEqual((ReadOnlySpan<byte>)[(byte)'I', (byte)'H', (byte)'D', (byte)'R'])) return false;
        width = BinaryPrimitives.ReadInt32BigEndian(file[16..]);
        height = BinaryPrimitives.ReadInt32BigEndian(file[20..]);
        return width > 0 && height > 0;
    }

    /// <summary>A JPEG is a row of segments: FF, kind, length, data. One of the kinds C0 to CF describes the picture.</summary>
    private static bool TryReadJpeg(ReadOnlySpan<byte> segments, out int width, out int height)
    {
        (width, height) = (0, 0);
        while (segments.Length >= 9 && segments[0] == 0xFF)
        {
            byte kind = segments[1];
            if (kind == 0xFF)
            {
                segments = segments[1..]; // Padding between segments.
                continue;
            }
            // C4, C8 and CC are tables, not pictures.
            if (kind is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                height = BinaryPrimitives.ReadUInt16BigEndian(segments[5..]);
                width = BinaryPrimitives.ReadUInt16BigEndian(segments[7..]);
                return true;
            }
            int length = BinaryPrimitives.ReadUInt16BigEndian(segments[2..]);
            if (length < 2 || 2 + length > segments.Length) return false;
            segments = segments[(2 + length)..];
        }
        return false;
    }
}
