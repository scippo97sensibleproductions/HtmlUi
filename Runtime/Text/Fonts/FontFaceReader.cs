#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Reads scalar face tables.</summary>
internal sealed class FontFaceReader
{
    private readonly SfntReader reader;

    private FontFaceReader(SfntReader reader) => this.reader = reader;

    /// <summary>Opens a font blob and reads its scalar tables.</summary>
    internal static FontFaceReader Open(byte[] ttf)
    {
        ArgumentNullException.ThrowIfNull(ttf);
        return new FontFaceReader(SfntReader.Parse(ttf));
    }

    /// <summary>The parsed sfnt directory, for the table readers built on it.</summary>
    internal SfntReader Reader => reader;

    /// <summary>Reads unitsPerEm and the loca format from head.</summary>
    internal (int UnitsPerEm, int IndexToLocFormat) ReadHead()
    {
        SfntReader.Slice head = reader.RequireTable("head");
        head.Require(0, 54);
        int unitsPerEm = head.U16(18);
        if (unitsPerEm == 0)
            throw new FormatException("head: unitsPerEm is zero");
        int indexToLocFormat = head.I16(50);
        if (indexToLocFormat is not (0 or 1))
            throw new FormatException("head: invalid indexToLocFormat");
        return (unitsPerEm, indexToLocFormat);
    }

    /// <summary>Reads hhea ascent, descent, line gap and metric count.</summary>
    internal (short Ascender, short Descender, short LineGap, int NumberOfHMetrics) ReadHhea()
    {
        SfntReader.Slice hhea = reader.RequireTable("hhea");
        hhea.Require(0, 36);
        return (hhea.I16(4), hhea.I16(6), hhea.I16(8), hhea.U16(34));
    }

    /// <summary>Reads the glyph count from maxp.</summary>
    internal int ReadGlyphCount()
    {
        SfntReader.Slice maxp = reader.RequireTable("maxp");
        maxp.Require(0, 6);
        return maxp.U16(4);
    }

    /// <summary>Reads advance widths in em, repeating the last metric for glyphs beyond numberOfHMetrics.</summary>
    internal float[] ReadAdvances(int numberOfHMetrics, int numGlyphs, int unitsPerEm)
    {
        SfntReader.Slice hmtx = reader.RequireTable("hmtx");
        hmtx.Require(0, numberOfHMetrics * 4);
        var advances = new float[numGlyphs];
        float lastAdvance = numberOfHMetrics > 0 ? hmtx.U16((numberOfHMetrics - 1) * 4) / (float)unitsPerEm : 0f;
        for (int i = 0; i < numGlyphs; i++)
            advances[i] = i < numberOfHMetrics ? hmtx.U16(i * 4) / (float)unitsPerEm : lastAdvance;
        return advances;
    }

    /// <summary>Reads OS/2 vertical metrics when present.</summary>
    internal Os2Metrics? ReadOs2()
    {
        if (!reader.TryGetTable("OS/2", out SfntReader.Slice os2))
            return null;
        // 78 bytes cover fsSelection (62), typo metrics (68..73) and win metrics (74..77).
        os2.Require(0, 78);
        bool useTypo = (os2.U16(62) & 0x0080) != 0;
        return new Os2Metrics(os2.I16(68), os2.I16(70), os2.I16(72), os2.U16(74), os2.U16(76), useTypo);
    }
}
