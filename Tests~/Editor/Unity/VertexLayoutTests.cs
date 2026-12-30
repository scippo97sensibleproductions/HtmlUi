using System.Runtime.InteropServices;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>PaintVertex layout must match the GPU vertex stride exactly.</summary>
[TestFixture]
internal sealed class VertexLayoutTests
{
    /// <summary>Paint vertex is140 bytes.</summary>
    [Test]
    public void PaintVertexIs140Bytes()
    {
        Assert.AreEqual(140, Marshal.SizeOf<PaintVertex>());
    }

    /// <summary>Descriptor stride matches paint vertex.</summary>
    [Test]
    public void DescriptorStrideMatchesPaintVertex()
    {
        // Position 3, Color 4, TexCoord0..6 four each: 35 floats total.
        int[] dimensions = { 3, 4, 4, 4, 4, 4, 4, 4, 4 };
        int stride = 0;
        foreach (int dimension in dimensions) stride += dimension * 4;
        Assert.AreEqual(Marshal.SizeOf<PaintVertex>(), stride);
    }
}
