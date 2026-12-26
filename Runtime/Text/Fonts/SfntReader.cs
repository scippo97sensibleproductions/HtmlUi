#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Parses the sfnt table directory and hands out bounds-checked slices, so truncated fonts fail naming the table.</summary>
internal sealed class SfntReader
{
    private readonly byte[] data;
    private readonly Dictionary<string, (int Offset, int Length)> tables;

    private SfntReader(byte[] data, Dictionary<string, (int Offset, int Length)> tables)
    {
        this.data = data;
        this.tables = tables;
    }

    /// <summary>Validates the scaler type, directory size, and that every table lies inside the file.</summary>
    internal static SfntReader Parse(byte[] data)
    {
        if (data.Length < 12)
            throw new FormatException("sfnt: truncated table directory");
        uint scaler = ReadU32Raw(data, 0);
        if (scaler == 0x74746366)
            throw new FormatException("ttcf: font collections are not supported");
        if (scaler == 0x4F54544F)
            throw new FormatException("CFF: OpenType fonts with CFF outlines are not supported; use a TrueType (.ttf) font");
        if (scaler is not (0x00010000 or 0x74727565))
            throw new FormatException("sfnt: unrecognized scaler type");
        int numTables = ReadU16Raw(data, 4);
        if (12L + (long)numTables * 16 > data.Length)
            throw new FormatException("sfnt: truncated table directory");
        var tables = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        for (int i = 0; i < numTables; i++)
        {
            int rec = 12 + i * 16;
            string tag = ReadTagRaw(data, rec);
            uint offset = ReadU32Raw(data, rec + 8);
            uint length = ReadU32Raw(data, rec + 12);
            if (offset > (uint)data.Length || length > (uint)data.Length - offset)
                throw new FormatException($"{tag}: table extends beyond end of file");
            tables[tag] = ((int)offset, (int)length);
        }
        return new SfntReader(data, tables);
    }

    /// <summary>Returns the slice for a table tag when the directory lists it.</summary>
    internal bool TryGetTable(string tag, out Slice slice)
    {
        if (tables.TryGetValue(tag, out var entry))
        {
            slice = new Slice(this, entry.Offset, entry.Length, tag);
            return true;
        }
        slice = new Slice(this, 0, 0, tag);
        return false;
    }

    /// <summary>Returns the slice for a required table, naming it in the error when absent.</summary>
    internal Slice RequireTable(string tag)
    {
        if (TryGetTable(tag, out Slice slice))
            return slice;
        throw new FormatException($"Missing required table '{tag}'");
    }

    /// <summary>Big-endian u16 at an absolute position, bounds-checked against table and file.</summary>
    internal ushort ReadU16(long pos, long end, string table)
    {
        Require(pos, 2, end, table);
        int p = (int)pos;
        return (ushort)((data[p] << 8) | data[p + 1]);
    }

    /// <summary>Big-endian u32 at an absolute position.</summary>
    internal uint ReadU32(long pos, long end, string table)
    {
        Require(pos, 4, end, table);
        int p = (int)pos;
        return ((uint)data[p] << 24) | ((uint)data[p + 1] << 16) | ((uint)data[p + 2] << 8) | data[p + 3];
    }

    /// <summary>One byte at an absolute position.</summary>
    internal byte ReadU8(long pos, long end, string table)
    {
        Require(pos, 1, end, table);
        return data[(int)pos];
    }

    /// <summary>Throws a FormatException naming the table when the range leaves the table or the file.</summary>
    internal void Require(long pos, long count, long end, string table)
    {
        if (pos < 0 || count < 0 || pos + count > end || pos + count > data.Length)
            throw new FormatException($"{table}: truncated");
    }

    private static ushort ReadU16Raw(byte[] data, int pos) => (ushort)((data[pos] << 8) | data[pos + 1]);

    /// <summary>Unchecked u32 for the directory, whose offsets were validated by hand first.</summary>
    private static uint ReadU32Raw(byte[] data, int pos) =>
        ((uint)data[pos] << 24) | ((uint)data[pos + 1] << 16) | ((uint)data[pos + 2] << 8) | data[pos + 3];

    /// <summary>Four-character tag at a directory record.</summary>
    private static string ReadTagRaw(byte[] data, int pos) =>
        new string(new[] { (char)data[pos], (char)data[pos + 1], (char)data[pos + 2], (char)data[pos + 3] });

    /// <summary>A table window with relative, bounds-checked reads; every failure names the table.</summary>
    internal readonly struct Slice
    {
        private readonly SfntReader owner;
        private readonly int start;
        private readonly int length;
        private readonly string name;

        /// <summary>Windows over the owner's data; reads are relative to the window start.</summary>
        internal Slice(SfntReader owner, int start, int length, string name)
        {
            this.owner = owner;
            this.start = start;
            this.length = length;
            this.name = name;
        }

        /// <summary>Window size in bytes.</summary>
        internal int Length => length;

        internal ushort U16(int rel) => owner.ReadU16((long)start + rel, (long)start + length, name);

        /// <summary>Signed big-endian i16 at a relative offset.</summary>
        internal short I16(int rel) => (short)U16(rel);

        internal uint U32(int rel) => owner.ReadU32((long)start + rel, (long)start + length, name);

        internal byte U8(int rel) => owner.ReadU8((long)start + rel, (long)start + length, name);

        /// <summary>Four-character tag at a relative offset.</summary>
        internal string Tag(int rel) =>
            new string(new[] { (char)U8(rel), (char)U8(rel + 1), (char)U8(rel + 2), (char)U8(rel + 3) });

        /// <summary>Throws naming this table when the relative range leaves the window.</summary>
        internal void Require(int rel, int count) =>
            owner.Require((long)start + rel, count, (long)start + length, name);

        /// <summary>A sub-window inside this one, bounds-checked.</summary>
        internal Slice Sub(int rel, int length, string name)
        {
            Require(rel, length);
            return new Slice(owner, start + rel, length, name);
        }
    }
}
