using System;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Sizes of pictures without unpacking them.</summary>
internal sealed class ImageHeaderTests
{
    [Test] public void PngStatesItsSizeInTheFirstChunk()
    {
        byte[] file = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 1, 0, 0, 0, 0, 32];
        Assert.IsTrue(ImageHeader.TryReadSize(file, out int width, out int height));
        Assert.AreEqual((256, 32), (width, height));
        Assert.IsFalse(ImageHeader.TryReadSize(file.AsSpan(0, 20), out _, out _));
    }

    [Test] public void JpegStatesItsSizeAfterOtherSegments()
    {
        byte[] file = [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2, 0xFF, 0xC4, 0, 3, 9, 0xFF, 0xFF, 0xC2, 0, 11, 8, 0xEA, 0x60, 0x01, 0x40, 3, 0, 0, 0];
        Assert.IsTrue(ImageHeader.TryReadSize(file, out int width, out int height));
        Assert.AreEqual((320, 60000), (width, height));
    }

    [Test] public void OtherOrDamagedDataHasNoSize()
    {
        Assert.IsFalse(ImageHeader.TryReadSize([], out _, out _));
        Assert.IsFalse(ImageHeader.TryReadSize("GIF89a, but not supported"u8, out _, out _));
        Assert.IsFalse(ImageHeader.TryReadSize([0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 1, 2, 3, 4, 5], out _, out _));
        Assert.IsFalse(ImageHeader.TryReadSize([0xFF, 0xD8, 0xFF, 0xE0, 0xFF, 0xFF, 1, 2, 3, 4, 5], out _, out _));
    }
}
