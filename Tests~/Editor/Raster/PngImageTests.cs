using System;
using System.IO;
using System.IO.Compression;
using HtmlUi.Raster;
using NUnit.Framework;

namespace HtmlUi.Tests.Raster;

/// <summary>PNG encode/decode and image-diff behaviour.</summary>
[TestFixture]
internal class PngImageTests
{
    static RasterImage SampleImage()
    {
        var img = new RasterImage(4, 3);
        for (int y = 0; y < 3; y++)
        for (int x = 0; x < 4; x++)
            img.SetPixel(x, y, (byte)(x * 60), (byte)(y * 80), (byte)((x + y) * 30), (byte)(200 - x * 10));
        return img;
    }

    /// <summary>PNG round trip preserves pixels.</summary>
    [Test]
    public void PngRoundTripPreservesPixels()
    {
        var img = SampleImage();
        var decoded = PngReader.Decode(PngWriter.Encode(img));
        Assert.AreEqual(img.Width, decoded.Width);
        Assert.AreEqual(img.Height, decoded.Height);
        CollectionAssert.AreEqual(img.Rgba, decoded.Rgba);
    }

    /// <summary>PNG load from file.</summary>
    [Test]
    public void PngLoadFromFile()
    {
        var img = SampleImage();
        string path = Path.Combine(Path.GetTempPath(), "htmlui-test-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            PngWriter.Save(img, path);
            var decoded = PngReader.Load(path);
            CollectionAssert.AreEqual(img.Rgba, decoded.Rgba);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    static byte[] BuildPng(int w, int h, int colorType, byte[] rawScanlines, byte[] plte = null, byte[] trns = null, int bitDepth = 8, int interlace = 0)
    {
        using var ms = new MemoryStream();
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string type, byte[] data)
        {
            uint len = (uint)data.Length;
            Span<byte> lb = stackalloc byte[4];
            lb[0] = (byte)(len >> 24); lb[1] = (byte)(len >> 16); lb[2] = (byte)(len >> 8); lb[3] = (byte)len;
            ms.Write(lb);
            byte[] tb = System.Text.Encoding.ASCII.GetBytes(type);
            ms.Write(tb);
            ms.Write(data);
            uint crc = TestCrc(tb); crc = TestCrcUpdate(crc, data) ^ 0xFFFFFFFFu;
            Span<byte> cb = stackalloc byte[4];
            cb[0] = (byte)(crc >> 24); cb[1] = (byte)(crc >> 16); cb[2] = (byte)(crc >> 8); cb[3] = (byte)crc;
            ms.Write(cb);
        }
        byte[] ihdr = new byte[13];
        ihdr[0] = (byte)(w >> 24); ihdr[1] = (byte)(w >> 16); ihdr[2] = (byte)(w >> 8); ihdr[3] = (byte)w;
        ihdr[4] = (byte)(h >> 24); ihdr[5] = (byte)(h >> 16); ihdr[6] = (byte)(h >> 8); ihdr[7] = (byte)h;
        ihdr[8] = (byte)bitDepth; ihdr[9] = (byte)colorType; ihdr[12] = (byte)interlace;
        Chunk("IHDR", ihdr);
        if (plte != null) Chunk("PLTE", plte);
        if (trns != null) Chunk("tRNS", trns);
        using (var cms = new MemoryStream())
        {
            using (var zs = new ZLibStream(cms, CompressionLevel.Optimal, true)) zs.Write(rawScanlines, 0, rawScanlines.Length);
            Chunk("IDAT", cms.ToArray());
        }
        Chunk("IEND", Array.Empty<byte>());
        return ms.ToArray();
    }

    static uint TestCrc(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        return TestCrcUpdate(crc, data);
    }

    static uint TestCrcUpdate(uint crc, ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < data.Length; i++)
        {
            crc ^= data[i];
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return crc;
    }

    /// <summary>Decode grey.</summary>
    [Test]
    public void DecodeGrey()
    {
        byte[] raw = { 0, 100, 200, 0, 50, 150 };
        var img = PngReader.Decode(BuildPng(2, 2, 0, raw));
        var p = img.GetPixel(1, 0);
        Assert.AreEqual(200, p.R); Assert.AreEqual(200, p.G); Assert.AreEqual(255, p.A);
    }

    /// <summary>Decode grey alpha.</summary>
    [Test]
    public void DecodeGreyAlpha()
    {
        byte[] raw = { 0, 80, 255, 40, 128 };
        var img = PngReader.Decode(BuildPng(2, 1, 4, raw));
        Assert.AreEqual(80, img.GetPixel(0, 0).R);
        Assert.AreEqual(128, img.GetPixel(1, 0).A);
    }

    /// <summary>Decode rgb.</summary>
    [Test]
    public void DecodeRgb()
    {
        byte[] raw = { 0, 255, 0, 0, 0, 255, 0 };
        var img = PngReader.Decode(BuildPng(2, 1, 2, raw));
        Assert.AreEqual(255, img.GetPixel(0, 0).R);
        Assert.AreEqual(255, img.GetPixel(1, 0).G);
        Assert.AreEqual(255, img.GetPixel(1, 0).A);
    }

    /// <summary>Decode rgba.</summary>
    [Test]
    public void DecodeRgba()
    {
        byte[] raw = { 0, 10, 20, 30, 40 };
        var img = PngReader.Decode(BuildPng(1, 1, 6, raw));
        var p = img.GetPixel(0, 0);
        Assert.AreEqual(10, p.R); Assert.AreEqual(40, p.A);
    }

    /// <summary>Decode grey trns makes matching transparent.</summary>
    [Test]
    public void DecodeGreyTrnsMakesMatchingTransparent()
    {
        // tRNS grey value 100 (2 bytes, big-endian): pixel 100 -> alpha 0, pixel 200 -> alpha 255.
        byte[] trns = { 0, 100 };
        byte[] raw = { 0, 100, 200 };
        var img = PngReader.Decode(BuildPng(2, 1, 0, raw, null, trns));
        Assert.AreEqual(0, img.GetPixel(0, 0).A);
        Assert.AreEqual(255, img.GetPixel(1, 0).A);
    }

    /// <summary>Decode rgb trns makes matching transparent.</summary>
    [Test]
    public void DecodeRgbTrnsMakesMatchingTransparent()
    {
        // Transparent colour (10,20,30): matching pixel -> alpha 0, other -> 255.
        byte[] trns = { 0, 10, 0, 20, 0, 30 };
        byte[] raw = { 0, 10, 20, 30, 10, 20, 31 };
        var img = PngReader.Decode(BuildPng(2, 1, 2, raw, null, trns));
        Assert.AreEqual(0, img.GetPixel(0, 0).A);
        Assert.AreEqual(255, img.GetPixel(1, 0).A);
    }

    /// <summary>Decode palette with trns.</summary>
    [Test]
    public void DecodePaletteWithTrns()
    {
        byte[] plte = { 255, 0, 0, 0, 255, 0 };
        byte[] trns = { 128, 255 };
        byte[] raw = { 0, 0, 1 };
        var img = PngReader.Decode(BuildPng(2, 1, 3, raw, plte, trns));
        Assert.AreEqual(255, img.GetPixel(0, 0).R);
        Assert.AreEqual(128, img.GetPixel(0, 0).A);
        Assert.AreEqual(255, img.GetPixel(1, 0).G);
        Assert.AreEqual(255, img.GetPixel(1, 0).A);
    }

    /// <summary>Decode filtered sub.</summary>
    [Test]
    public void DecodeFilteredSub()
    {
        byte[] raw = { 1, 100, 20, 30 };
        var img = PngReader.Decode(BuildPng(3, 1, 0, raw));
        Assert.AreEqual(100, img.GetPixel(0, 0).R);
        Assert.AreEqual(120, img.GetPixel(1, 0).R);
        Assert.AreEqual(150, img.GetPixel(2, 0).R);
    }

    /// <summary>Decode filtered paeth.</summary>
    [Test]
    public void DecodeFilteredPaeth()
    {
        byte[] raw = { 0, 10, 20, 4, 5, 5 };
        var img = PngReader.Decode(BuildPng(2, 2, 0, raw));
        Assert.AreEqual(15, img.GetPixel(0, 1).R);
        Assert.AreEqual(25, img.GetPixel(1, 1).R);
    }

    /// <summary>Decode interlaced throws.</summary>
    [Test]
    public void DecodeInterlacedThrows()
    {
        byte[] png = PngWriter.Encode(new RasterImage(1, 1));
        png[8 + 8 + 12] = 1;
        Assert.Throws<NotSupportedException>(() => PngReader.Decode(png));
    }

    /// <summary>Decode oversized side throws.</summary>
    [Test]
    public void DecodeOversizedSideThrows()
    {
        byte[] raw = { 0, 0 };
        byte[] png = BuildPng(16385, 1, 0, raw);
        Assert.Throws<NotSupportedException>(() => PngReader.Decode(png));
    }

    /// <summary>Decode truncated throws invalid or unsupported only.</summary>
    [Test]
    public void DecodeTruncatedThrowsInvalidOrUnsupportedOnly()
    {
        byte[] png = PngWriter.Encode(SampleImage());
        for (int cut = 0; cut < png.Length; cut++)
        {
            byte[] slice = png.AsSpan(0, cut).ToArray();
            try { PngReader.Decode(slice); }
            catch (InvalidDataException) { }
            catch (NotSupportedException) { }
        }
    }

    /// <summary>Decode random bytes throw invalid or unsupported only.</summary>
    [Test]
    public void DecodeRandomBytesThrowInvalidOrUnsupportedOnly()
    {
        var rng = new SeededRandom(12345);
        for (int trial = 0; trial < 200; trial++)
        {
            int len = rng.Next(0, 200);
            byte[] data = new byte[len];
            rng.NextBytes(data);
            try { PngReader.Decode(data); }
            catch (InvalidDataException) { }
            catch (NotSupportedException) { }
        }
    }

    /// <summary>Decode mutated valid PNG throws invalid or unsupported only.</summary>
    [Test]
    public void DecodeMutatedValidPngThrowsInvalidOrUnsupportedOnly()
    {
        byte[] png = PngWriter.Encode(SampleImage());
        var rng = new SeededRandom(999);
        for (int trial = 0; trial < 200; trial++)
        {
            byte[] mutated = (byte[])png.Clone();
            int flips = rng.Next(1, 6);
            for (int f = 0; f < flips; f++)
                mutated[rng.Next(mutated.Length)] = (byte)rng.Next(256);
            try { PngReader.Decode(mutated); }
            catch (InvalidDataException) { }
            catch (NotSupportedException) { }
        }
    }

    /// <summary>Diff identical images.</summary>
    [Test]
    public void DiffIdenticalImages()
    {
        var a = SampleImage();
        var b = PngReader.Decode(PngWriter.Encode(a));
        var r = ImageDiff.Compare(a, b, 0, null);
        Assert.AreEqual(0, r.DifferentPixelPercent, 1e-9);
        Assert.AreEqual(0, r.MaxError);
        Assert.AreEqual(0, r.MeanAbsoluteError, 1e-9);
    }

    /// <summary>Diff detects difference.</summary>
    [Test]
    public void DiffDetectsDifference()
    {
        var a = new RasterImage(2, 1);
        a.Clear(0, 0, 0, 255);
        var b = new RasterImage(2, 1);
        b.Clear(255, 255, 255, 255);
        var r = ImageDiff.Compare(a, b, 0, null);
        Assert.AreEqual(100, r.DifferentPixelPercent, 1e-9);
        Assert.AreEqual(255, r.MaxError);
        // Hand-computed: per pixel |dr|+|dg|+|db|+|da| = 255*3+0, /4 = 191.25 on the 0..255 scale.
        Assert.AreEqual(191.25, r.MeanAbsoluteError, 1e-9);
    }

    /// <summary>Diff tolerance ignores small errors.</summary>
    [Test]
    public void DiffToleranceIgnoresSmallErrors()
    {
        var a = new RasterImage(1, 1);
        a.SetPixel(0, 0, 100, 100, 100, 255);
        var b = new RasterImage(1, 1);
        b.SetPixel(0, 0, 110, 100, 100, 255);
        var r = ImageDiff.Compare(a, b, 20, null);
        Assert.AreEqual(0, r.DifferentPixelPercent);
        Assert.AreEqual(10, r.MaxError);
        Assert.AreEqual(2.5, r.MeanAbsoluteError, 1e-9);
    }

    /// <summary>Diff writes magenta for differing and dimmed otherwise.</summary>
    [Test]
    public void DiffWritesMagentaForDifferingAndDimmedOtherwise()
    {
        var a = new RasterImage(2, 1);
        a.SetPixel(0, 0, 0, 0, 0, 255);
        a.SetPixel(1, 0, 100, 200, 50, 255);
        var b = new RasterImage(2, 1);
        b.SetPixel(0, 0, 255, 255, 255, 255);
        b.SetPixel(1, 0, 100, 200, 50, 255);
        var dout = new RasterImage(2, 1);
        ImageDiff.Compare(a, b, 0, dout);
        var diff = dout.GetPixel(0, 0);
        Assert.AreEqual(255, diff.R); Assert.AreEqual(0, diff.G); Assert.AreEqual(255, diff.B); Assert.AreEqual(255, diff.A);
        var same = dout.GetPixel(1, 0);
        Assert.AreEqual(75, same.R); Assert.AreEqual(150, same.G); Assert.AreEqual(37, same.B);
    }

    /// <summary>Diff size mismatch throws.</summary>
    [Test]
    public void DiffSizeMismatchThrows()
    {
        Assert.Throws<ArgumentException>(() => ImageDiff.Compare(new RasterImage(2, 2), new RasterImage(3, 2), 0, null));
    }
}
