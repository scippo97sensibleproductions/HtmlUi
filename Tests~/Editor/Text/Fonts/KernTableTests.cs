using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>The old kern table, next to subtables this reader does not know.</summary>
internal sealed class KernTableTests
{
    /// <summary>A short unknown subtable at the end does not spoil the others.</summary>
    [Test]
    public void AShortUnknownSubtableAtTheEndDoesNotSpoilTheOthers()
    {
        // One pair in format 0, then a format 2 subtable that is nothing but its header.
        var table = new byte[4 + 20 + 6];
        FontBytes.PutU16(table, 2, 2);
        FontBytes.PutU16(table, 6, 20);
        FontBytes.PutU16(table, 8, 0x0001);
        FontBytes.PutU16(table, 10, 1);
        FontBytes.PutU16(table, 18, 5);
        FontBytes.PutU16(table, 20, 6);
        FontBytes.PutI16(table, 22, -100);
        FontBytes.PutU16(table, 26, 6);
        FontBytes.PutU16(table, 28, 0x0201);
        var font = SfntReader.Parse(FontBytes.WithTable(FontBytes.Roboto("RobotoCondensed-Regular.ttf"), "GPOS", table));
        Assert.IsTrue(font.TryGetTable("GPOS", out SfntReader.Slice slice));
        Assert.AreEqual(-0.1f, KernTable.Parse(slice, 1000f).Kerning(5, 6), 1e-6f);
    }
}
