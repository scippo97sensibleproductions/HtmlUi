#nullable enable
using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace HtmlUi.Raster;

/// <summary>Encodes images as 8-bit RGBA PNG so screenshots can be compared and shipped without an editor.</summary>
public static class PngWriter
{
    /// <summary>Writes the image to a file as PNG.</summary>
    public static void Save(RasterImage image, string path)
    {
        File.WriteAllBytes(path, Encode(image));
    }

    /// <summary>Encodes the image as PNG bytes.</summary>
    public static byte[] Encode(RasterImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        using var ms = new MemoryStream();
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.Slice(0, 4), (uint)image.Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.Slice(4, 4), (uint)image.Height);
        ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        WriteChunk(ms, "IHDR", ihdr);

        int stride = image.Width * 4 + 1;
        byte[] raw = new byte[checked(stride * image.Height)];
        for (int y = 0; y < image.Height; y++)
        {
            raw[y * stride] = 0;
            ((byte[])image.Rgba).AsSpan(y * image.Width * 4, image.Width * 4).CopyTo(raw.AsSpan(y * stride + 1, image.Width * 4));
        }
        byte[] compressed;
        using (var cms = new MemoryStream())
        {
            using (var zs = new ZLibStream(cms, CompressionLevel.Optimal, leaveOpen: true))
                zs.Write(raw, 0, raw.Length);
            compressed = cms.ToArray();
        }
        WriteChunk(ms, "IDAT", compressed);
        WriteChunk(ms, "IEND", ReadOnlySpan<byte>.Empty);
        return ms.ToArray();
    }

    /// <summary>Writes length, type, data and CRC of one chunk.</summary>
    private static void WriteChunk(Stream s, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, (uint)data.Length);
        s.Write(lenBuf);
        Span<byte> typeBuf = stackalloc byte[4];
        for (int i = 0; i < 4; i++) typeBuf[i] = (byte)type[i];
        s.Write(typeBuf);
        s.Write(data);
        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, typeBuf);
        crc = UpdateCrc(crc, data) ^ 0xFFFFFFFFu;
        Span<byte> crcBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBuf, crc);
        s.Write(crcBuf);
    }

    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }
        return table;
    }

    /// <summary>CRC-32 (IEEE) running update (table-driven).</summary>
    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> data)
    {
        var table = CrcTable;
        for (int i = 0; i < data.Length; i++)
            crc = table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        return crc;
    }
}
