#nullable enable
namespace HtmlUi.Text;

/// <summary>Decodes one composite component record.</summary>
internal static class CompositeComponentReader
{
    /// <summary>Reads flags, arguments, and optional scale from the glyph stream.</summary>
    internal static CompositeComponent Read(SfntReader.Slice glyph, ref int pos)
    {
        glyph.Require(pos, 4);
        int flags = glyph.U16(pos);
        int componentGlyph = glyph.U16(pos + 2);
        pos += 4;
        (float dx, float dy) = ReadOffset(glyph, flags, ref pos);
        (float xx, float xy, float yx, float yy) = ReadMatrix(glyph, flags, ref pos);
        bool more = (flags & 0x0020) != 0;
        return new CompositeComponent(componentGlyph, dx, dy, xx, xy, yx, yy, more);
    }

    /// <summary>Component arguments: word or byte pairs; only XY arguments carry a real offset.</summary>
    private static (float Dx, float Dy) ReadOffset(SfntReader.Slice glyph, int flags, ref int pos)
    {
        float arg1;
        float arg2;
        if ((flags & 0x0001) != 0)
        {
            glyph.Require(pos, 4);
            arg1 = glyph.I16(pos);
            arg2 = glyph.I16(pos + 2);
            pos += 4;
        }
        else
        {
            glyph.Require(pos, 2);
            arg1 = (sbyte)glyph.U8(pos);
            arg2 = (sbyte)glyph.U8(pos + 1);
            pos += 2;
        }
        // Point-matching arguments carry no offset; only XY arguments move the component.
        return (flags & 0x0002) != 0 ? (arg1, arg2) : (0f, 0f);
    }

    /// <summary>Optional scale: uniform, per-axis, or a full 2x2, in F2DOT14.</summary>
    private static (float Xx, float Xy, float Yx, float Yy) ReadMatrix(SfntReader.Slice glyph, int flags, ref int pos)
    {
        if ((flags & 0x0008) != 0)
        {
            glyph.Require(pos, 2);
            float s = F2Dot14(glyph.I16(pos));
            pos += 2;
            return (s, 0f, 0f, s);
        }
        if ((flags & 0x0040) != 0)
        {
            glyph.Require(pos, 4);
            float xx = F2Dot14(glyph.I16(pos));
            float yy = F2Dot14(glyph.I16(pos + 2));
            pos += 4;
            return (xx, 0f, 0f, yy);
        }
        if ((flags & 0x0080) != 0)
        {
            // File order is xscale, scale01, scale10, yscale.
            glyph.Require(pos, 8);
            float xx = F2Dot14(glyph.I16(pos));
            float xy = F2Dot14(glyph.I16(pos + 2));
            float yx = F2Dot14(glyph.I16(pos + 4));
            float yy = F2Dot14(glyph.I16(pos + 6));
            pos += 8;
            return (xx, xy, yx, yy);
        }
        return (1f, 0f, 0f, 1f);
    }

    private static float F2Dot14(short value) => value / 16384f;
}
