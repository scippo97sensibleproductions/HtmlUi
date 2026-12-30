using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Builds modified font bytes by replacing or adding tables in a source font and rebuilding the directory.</summary>
internal static class FontBytes
{
    /// <summary>Loads a shipped test font so a test can mutate single tables.</summary>
    public static byte[] Roboto(string fileName = "RobotoCondensed-Regular.ttf") =>
        File.ReadAllBytes(TestPaths.Font(fileName));

    /// <summary>Returns a copy of the font with one table replaced or added and the directory rebuilt.</summary>
    public static byte[] WithTable(byte[] font, string tag, byte[] replacement)
    {
        var tables = ReadTables(font);
        tables[tag] = replacement;
        return Build(font, tables);
    }

    /// <summary>Returns a copy of the font without a table and with the directory rebuilt.</summary>
    public static byte[] WithoutTable(byte[] font, string tag)
    {
        var tables = ReadTables(font);
        tables.Remove(tag);
        return Build(font, tables);
    }

    /// <summary>Returns a copy of the font with the scaler type replaced, e.g. OTTO for CFF tests.</summary>
    public static byte[] WithScaler(byte[] font, string scaler)
    {
        byte[] copy = (byte[])font.Clone();
        byte[] tag = Encoding.ASCII.GetBytes(scaler);
        Array.Copy(tag, 0, copy, 0, 4);
        return copy;
    }

    /// <summary>Splits a font blob into its tables keyed by tag in directory order.</summary>
    public static Dictionary<string, byte[]> ReadTables(byte[] font)
    {
        ushort count = U16(font, 4);
        var tables = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            int rec = 12 + i * 16;
            string tag = Encoding.ASCII.GetString(font, rec, 4);
            uint offset = U32(font, rec + 8);
            uint length = U32(font, rec + 12);
            byte[] body = new byte[length];
            Array.Copy(font, offset, body, 0, (int)length);
            tables[tag] = body;
        }
        return tables;
    }

    /// <summary>Looks up the glyph index of a character using the font's own cmap through a loaded face.</summary>
    public static HtmlUi.Text.FontFace Load(byte[] font, string name = "synthetic") =>
        HtmlUi.Text.FontFace.Load(font, name);

    internal static ushort U16(byte[] data, int pos) => (ushort)((data[pos] << 8) | data[pos + 1]);
    /// <summary>I16.</summary>
    internal static short I16(byte[] data, int pos) => (short)U16(data, pos);
    /// <summary>U32.</summary>
    internal static uint U32(byte[] data, int pos) =>
        ((uint)data[pos] << 24) | ((uint)data[pos + 1] << 16) | ((uint)data[pos + 2] << 8) | data[pos + 3];
    /// <summary>Put u16.</summary>
    internal static void PutU16(byte[] data, int pos, int value)
    {
        data[pos] = (byte)(value >> 8);
        data[pos + 1] = (byte)value;
    }
    /// <summary>Put i16.</summary>
    internal static void PutI16(byte[] data, int pos, int value) => PutU16(data, pos, value);
    /// <summary>Put u32.</summary>
    internal static void PutU32(byte[] data, int pos, uint value)
    {
        data[pos] = (byte)(value >> 24);
        data[pos + 1] = (byte)(value >> 16);
        data[pos + 2] = (byte)(value >> 8);
        data[pos + 3] = (byte)value;
    }
    /// <summary>Put tag.</summary>
    internal static void PutTag(byte[] data, int pos, string tag)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(tag);
        Array.Copy(bytes, 0, data, pos, 4);
    }

    /// <summary>Build.</summary>
    private static byte[] Build(byte[] font, Dictionary<string, byte[]> tables)
    {
        byte[] scaler = new byte[4];
        Array.Copy(font, 0, scaler, 0, 4);
        var tags = new List<string>(tables.Keys);
        var stream = new MemoryStream();
        stream.Write(scaler, 0, 4);
        WriteU16(stream, tables.Count);
        WriteU16(stream, 0);
        WriteU16(stream, 0);
        WriteU16(stream, 0);
        int headerSize = 12 + tables.Count * 16;
        int offset = headerSize;
        var offsets = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string tag in tags)
        {
            // Align table data to 4 bytes like real fonts do.
            int pad = (4 - offset % 4) % 4;
            offset += pad;
            offsets[tag] = offset;
            offset += tables[tag].Length;
        }
        foreach (string tag in tags)
        {
            WriteTag(stream, tag);
            WriteU32(stream, 0);
            WriteU32(stream, (uint)offsets[tag]);
            WriteU32(stream, (uint)tables[tag].Length);
        }
        foreach (string tag in tags)
        {
            int pad = (4 - (int)stream.Position % 4) % 4;
            for (int i = 0; i < pad; i++)
                stream.WriteByte(0);
            stream.Write(tables[tag], 0, tables[tag].Length);
        }
        return stream.ToArray();
    }

    private static void WriteU16(MemoryStream s, int v) { s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
    private static void WriteU32(MemoryStream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
    private static void WriteTag(MemoryStream s, string tag) { foreach (byte b in Encoding.ASCII.GetBytes(tag)) s.WriteByte(b); }
}
