using System;
using System.IO;
using NUnit.Framework;
using HtmlUi.Text;

namespace HtmlUi.Tests.Text.Fonts;

/// <summary>Exercises the TrueType reader against the shipped condensed test faces.</summary>
[TestFixture]
internal class FontFaceTests
{
    private static FontFace Load(string file) => FontFace.Load(File.ReadAllBytes(TestPaths.Font(file)), file);

    /// <summary>Units per em is2048.</summary>
    [Test]
    public void UnitsPerEmIs2048()
    {
        Assert.AreEqual(2048, Load("RobotoCondensed-Regular.ttf").UnitsPerEm);
        Assert.AreEqual(2048, Load("RobotoCondensed-Bold.ttf").UnitsPerEm);
        Assert.AreEqual(2048, Load("RobotoCondensed-BoldItalic.ttf").UnitsPerEm);
    }

    /// <summary>Cmap maps common characters.</summary>
    [Test]
    public void CmapMapsCommonCharacters()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.That(face.GlyphIndex('A'), Is.GreaterThan(0));
        Assert.That(face.GlyphIndex(' '), Is.GreaterThan(0));
        Assert.That(face.GlyphIndex(0x00B7), Is.GreaterThan(0));
        Assert.That(face.GlyphIndex(0x2026), Is.GreaterThan(0));
    }

    /// <summary>Cmap missing returns zero.</summary>
    [Test]
    public void CmapMissingReturnsZero()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.AreEqual(0, face.GlyphIndex(0x25C4));
    }

    /// <summary>Known contours.</summary>
    [Test]
    public void KnownContours()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.AreEqual(1, face.Outline(face.GlyphIndex('I')).Contours.Count);
        Assert.AreEqual(2, face.Outline(face.GlyphIndex('O')).Contours.Count);
        Assert.AreEqual(3, face.Outline(face.GlyphIndex('B')).Contours.Count);
    }

    /// <summary>Composite has more contours than base.</summary>
    [Test]
    public void CompositeHasMoreContoursThanBase()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        int accented = face.Outline(face.GlyphIndex(0x00E9)).Contours.Count;
        int plain = face.Outline(face.GlyphIndex('e')).Contours.Count;
        Assert.That(accented, Is.GreaterThan(plain));
    }

    /// <summary>Advances positive.</summary>
    [Test]
    public void AdvancesPositive()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.That(face.Advance(face.GlyphIndex('A')), Is.GreaterThan(0f));
        Assert.That(face.Advance(face.GlyphIndex('m')), Is.GreaterThan(0f));
        Assert.That(face.Advance(face.GlyphIndex(' ')), Is.GreaterThan(0f));
    }

    /// <summary>Av kerning negative.</summary>
    [TestCase("RobotoCondensed-Regular.ttf")]
    [TestCase("RobotoCondensed-Bold.ttf")]
    [TestCase("RobotoCondensed-BoldItalic.ttf")]
    public void AvKerningNegative(string file)
    {
        FontFace face = Load(file);
        float kerning = face.Kerning(face.GlyphIndex('A'), face.GlyphIndex('V'));
        Assert.That(kerning, Is.LessThan(0f), file);
    }

    /// <summary>Metrics order and sign.</summary>
    [Test]
    public void MetricsOrderAndSign()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.That(face.Ascender, Is.GreaterThan(face.Descender));
        Assert.That(face.Descender, Is.LessThan(0f));
        Assert.That(face.Ascender - face.Descender + face.LineGap, Is.GreaterThan(0f));
    }

    /// <summary>Space outline empty.</summary>
    [Test]
    public void SpaceOutlineEmpty()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        Assert.AreEqual(0, face.Outline(face.GlyphIndex(' ')).Contours.Count);
    }

    /// <summary>Outline cached same instance.</summary>
    [Test]
    public void OutlineCachedSameInstance()
    {
        FontFace face = Load("RobotoCondensed-Regular.ttf");
        int glyph = face.GlyphIndex('A');
        Assert.AreSame(face.Outline(glyph), face.Outline(glyph));
    }

    /// <summary>Truncated at fifty positions throws format only.</summary>
    [Test]
    public void TruncatedAtFiftyPositionsThrowsFormatOnly()
    {
        byte[] full = File.ReadAllBytes(TestPaths.Font("RobotoCondensed-Regular.ttf"));
        for (int i = 0; i < 50; i++)
        {
            int length = (int)((long)full.Length * i / 50);
            byte[] cut = new byte[length];
            Array.Copy(full, cut, length);
            try
            {
                FontFace.Load(cut, "truncated.ttf");
                Assert.Fail("length " + length + " unexpectedly loaded");
            }
            catch (FormatException)
            {
            }
            catch (Exception ex) when (ex is not AssertionException)
            {
                Assert.Fail("length " + length + " threw " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
