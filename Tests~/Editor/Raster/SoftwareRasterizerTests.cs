using System;
using HtmlUi.Css;
using HtmlUi.Paint;
using HtmlUi.Raster;
using NUnit.Framework;

namespace HtmlUi.Tests.Raster;

/// <summary>Geometry, coverage and blending behaviour of the software renderer.</summary>
[TestFixture]
internal class SoftwareRasterizerTests
{
    /// <summary>Pixel aligned solid quad is exact with no bleeding.</summary>
    [Test]
    public void PixelAlignedSolidQuadIsExactWithNoBleeding()
    {
        var img = RasterTestHelpers.RenderSingle(16, 16, list =>
        {
            RasterTestHelpers.AddQuad(list, 4, 4, 12, 12, 8, 8, 4, 4, new Color4(1f, 0f, 0f, 1f));
        }, null, Color4.White);
        var inside = img.GetPixel(8, 8);
        Assert.AreEqual(255, inside.R);
        Assert.AreEqual(0, inside.G);
        Assert.AreEqual(0, inside.B);
        Assert.AreEqual(255, inside.A);
        var outside = img.GetPixel(0, 0);
        Assert.AreEqual(255, outside.R);
        Assert.AreEqual(255, outside.G);
    }

    /// <summary>Half pixel edge gives fifty percent coverage.</summary>
    [Test]
    public void HalfPixelEdgeGivesFiftyPercentCoverage()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            // Inflated by 1px per contract: box 0.5..3.5 (half 1.5), quad -0.5..4.5, LX from -2.5..2.5.
            RasterTestHelpers.AddQuad(list, -0.5f, -1f, 4.5f, 9f, 2f, 4f, 2.5f, 5f, new Color4(1f, 0f, 0f, 1f));
            var dl = list;
            for (int i = 0; i < dl.VertexCount; i++)
            {
                var v = dl.VertexAt(i);
                v.HX = 1.5f; v.HY = 4f;
                dl.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        var left = img.GetPixel(0, 4);
        Assert.AreEqual(128, left.G, 2);
        var inside = img.GetPixel(1, 4);
        Assert.AreEqual(0, inside.G, 2);
        var outside = img.GetPixel(4, 4);
        Assert.AreEqual(255, outside.G);
        var right = img.GetPixel(3, 4);
        Assert.AreEqual(128, right.G, 2);
    }

    /// <summary>Shared edge drawn once with uniform colour.</summary>
    [Test]
    public void SharedEdgeDrawnOnceWithUniformColour()
    {
        var img = RasterTestHelpers.RenderSingle(16, 16, list =>
        {
            var c = new Color4(1f, 0f, 0f, 0.5f);
            RasterTestHelpers.AddQuad(list, 0, 0, 8, 8, 4, 4, 4, 4, c);
            RasterTestHelpers.AddQuad(list, 8, 0, 16, 8, 12, 4, 4, 4, c);
            RasterTestHelpers.AddQuad(list, 0, 8, 8, 16, 4, 12, 4, 4, c);
            RasterTestHelpers.AddQuad(list, 8, 8, 16, 16, 12, 12, 4, 4, c);
        }, null, Color4.White);
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            var p = img.GetPixel(x, y);
            Assert.AreEqual(255, p.R, $"R at {x},{y}");
            Assert.AreEqual(128, p.G, 2, $"G at {x},{y}");
            Assert.AreEqual(128, p.B, 2, $"B at {x},{y}");
        }
    }

    /// <summary>Rounded corners are symmetric.</summary>
    [Test]
    public void RoundedCornersAreSymmetric()
    {
        var img = RasterTestHelpers.RenderSingle(32, 32, list =>
        {
            RasterTestHelpers.AddQuad(list, 2, 2, 30, 30, 16, 16, 14, 14, new Color4(1f, 0f, 0f, 1f), PaintMode.Solid, default, 0f, 8f);
        }, null, Color4.White);
        int tl = img.GetPixel(3, 3).G;
        int tr = img.GetPixel(28, 3).G;
        int bl = img.GetPixel(3, 28).G;
        int br = img.GetPixel(28, 28).G;
        Assert.AreEqual(tl, tr);
        Assert.AreEqual(tl, bl);
        Assert.AreEqual(tl, br);
        Assert.AreEqual(0, img.GetPixel(16, 16).G);
    }

    /// <summary>Asymmetric radius uses quadrant corner only.</summary>
    [Test]
    public void AsymmetricRadiusUsesQuadrantCornerOnly()
    {
        // Box 2..18 (centre 10,10, half 8,8), only RTL=8, others 0 (hand-computed):
        // pixel (3,3) centre L=(-6.5,-6.5): q=(0.5,0.5), sd=sqrt(0.5)-8 <0 deeply inside? No: with r=8 the corner arc
        // cuts it almost completely. Pixel (16,3) centre L=(6.5,-6.5) uses RTR=0 -> fully painted red.
        var img = RasterTestHelpers.RenderSingle(20, 20, list =>
        {
            RasterTestHelpers.AddQuad(list, 2, 2, 18, 18, 10, 10, 8, 8, new Color4(1f, 0f, 0f, 1f));
            for (int i = 0; i < list.VertexCount; i++)
            {
                var v = list.VertexAt(i);
                v.RTL = 8f; v.RTR = 0f; v.RBR = 0f; v.RBL = 0f;
                list.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        Assert.AreEqual(0, img.GetPixel(16, 3).G);
        Assert.AreEqual(255, img.GetPixel(3, 3).G);
        Assert.AreEqual(0, img.GetPixel(16, 16).G);
    }

    /// <summary>Border ring is painted.</summary>
    [Test]
    public void BorderRingIsPainted()
    {
        var img = RasterTestHelpers.RenderSingle(20, 20, list =>
        {
            RasterTestHelpers.AddQuad(list, 2, 2, 18, 18, 10, 10, 8, 8, new Color4(1f, 0f, 0f, 1f), PaintMode.Border);
            var dl = list;
            for (int i = dl.VertexCount - 4; i < dl.VertexCount; i++)
            {
                var v = dl.VertexAt(i);
                v.BT = 3f; v.BR = 3f; v.BB = 3f; v.BL = 3f;
                dl.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        Assert.AreEqual(255, img.GetPixel(10, 3).R);
        Assert.AreEqual(0, img.GetPixel(10, 3).G);
        Assert.AreEqual(255, img.GetPixel(10, 10).G);
    }

    /// <summary>Border asymmetric left only paints left strip.</summary>
    [Test]
    public void BorderAsymmetricLeftOnlyPaintsLeftStrip()
    {
        // Contract test by hand: 40x20 box, BL=10, others 0. Inflated quad 1px: box spans 0..40 x 0..20,
        // centre (20,10), half (20,10); inner half = (20-5,10)=(15,10), centre c=((10-0)/2,0)=(5,0) in L space.
        // Vertex LX covers -21..21; pixel x centre c => Lx = c-20. Painted where outer=1 and inner=0:
        // outer covers Lx in [-20,20]; inner covers [5-15,5+15]=[-10,20] -> only Lx<-10 painted => x<10.
        var img = RasterTestHelpers.RenderSingle(40, 20, list =>
        {
            RasterTestHelpers.AddQuad(list, -1, -1, 41, 21, 20, 10, 21, 11, new Color4(1f, 0f, 0f, 1f), PaintMode.Border);
            for (int i = 0; i < list.VertexCount; i++)
            {
                var v = list.VertexAt(i);
                v.HX = 20f; v.HY = 10f;
                v.BT = 0f; v.BR = 0f; v.BB = 0f; v.BL = 10f;
                list.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        for (int x = 0; x < 10; x++)
            Assert.AreEqual(0, img.GetPixel(x, 10).G, $"x={x} should be painted");
        for (int x = 10; x < 40; x++)
            Assert.AreEqual(255, img.GetPixel(x, 10).G, $"x={x} should be empty");
    }

    /// <summary>Outer shadow with zero blur is cut out under box.</summary>
    [Test]
    public void OuterShadowWithZeroBlurIsCutOutUnderBox()
    {
        var img = RasterTestHelpers.RenderSingle(32, 32, list =>
        {
            RasterTestHelpers.AddQuad(list, 8, 8, 20, 20, 14, 14, 6, 6, new Color4(0f, 0f, 0f, 1f), PaintMode.OuterShadow, default, 0f);
            var dl = list;
            for (int i = dl.VertexCount - 4; i < dl.VertexCount; i++)
            {
                var v = dl.VertexAt(i);
                v.HX = 6f; v.HY = 6f;
                v.BT = 4f; v.BR = 4f; v.BB = 5f; v.BL = 5f;
                dl.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        var underBox = img.GetPixel(14, 14);
        Assert.AreEqual(255, underBox.G);
        var shadowBand = img.GetPixel(10, 10);
        Assert.AreEqual(0, shadowBand.G, 2);
    }

    /// <summary>Inset shadow band is painted inside edges.</summary>
    [Test]
    public void InsetShadowBandIsPaintedInsideEdges()
    {
        var img = RasterTestHelpers.RenderSingle(20, 20, list =>
        {
            RasterTestHelpers.AddQuad(list, 1, 1, 19, 19, 10, 10, 9, 9, new Color4(0f, 0f, 0f, 1f), PaintMode.InsetShadow, default, 0f);
            var dl = list;
            for (int i = dl.VertexCount - 4; i < dl.VertexCount; i++)
            {
                var v = dl.VertexAt(i);
                v.HX = 8f; v.HY = 8f;
                v.BT = 0f; v.BR = 0f; v.BB = 5f; v.BL = 5f;
                dl.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        Assert.AreEqual(0, img.GetPixel(3, 10).G);
        Assert.AreEqual(255, img.GetPixel(10, 10).G);
    }

    /// <summary>Clip limits painting.</summary>
    [Test]
    public void ClipLimitsPainting()
    {
        var img = RasterTestHelpers.RenderSingle(16, 16, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 16, 16, 8, 8, 8, 8, new Color4(1f, 0f, 0f, 1f));
            var dl = list;
            for (int i = 0; i < dl.VertexCount; i++)
            {
                var v = dl.VertexAt(i);
                v.CX = 0f; v.CY = 0f; v.CHX = 4f; v.CHY = 4f; v.CAX = 1f; v.CAY = 1f;
                dl.SetVertexAt(i, v);
            }
        }, null, Color4.White);
        Assert.AreEqual(0, img.GetPixel(8, 8).G);
        Assert.Less(img.GetPixel(13, 13).G, 255);
    }

    /// <summary>Blending order is paint order.</summary>
    [Test]
    public void BlendingOrderIsPaintOrder()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 8, 8, 4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f));
            RasterTestHelpers.AddQuad(list, 0, 0, 8, 8, 4, 4, 4, 4, new Color4(0f, 0f, 1f, 0.5f));
        }, null, Color4.White);
        var p = img.GetPixel(4, 4);
        Assert.AreEqual(128, p.R, 2);
        Assert.AreEqual(0, p.G);
        Assert.AreEqual(128, p.B, 2);
    }

    /// <summary>Texture repeat tiles.</summary>
    [Test]
    public void TextureRepeatTiles()
    {
        byte[] data = { 255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 255, 255 };
        var rectex = TextureRef.Image("t", false, true);
        var tex = RasterTexture.Rgba(data, 2, 2, repeat: true);
        var provider = new RasterTestHelpers.FixedTextures(_ => tex);
        var img = RasterTestHelpers.RenderSingle(4, 4, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 4, 4, 2, 2, 2, 2, Color4.White, PaintMode.Texture, rectex, 0f, 0f, 0f, 0f, 2f, 2f);
        }, provider, Color4.White);
        Assert.AreEqual(img.GetPixel(0, 0).R, img.GetPixel(2, 0).R);
        Assert.AreEqual(img.GetPixel(0, 0).G, img.GetPixel(0, 2).G);
        Assert.AreEqual(255, img.GetPixel(0, 0).R, 30);
    }

    /// <summary>Texture nearest pixelated.</summary>
    [Test]
    public void TextureNearestPixelated()
    {
        byte[] data = { 255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 255, 255 };
        var rectex = TextureRef.Image("t", true, false);
        var tex = RasterTexture.Rgba(data, 2, 2, repeat: false, pixelated: true);
        var provider = new RasterTestHelpers.FixedTextures(_ => tex);
        var img = RasterTestHelpers.RenderSingle(4, 4, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 4, 4, 2, 2, 2, 2, Color4.White, PaintMode.Texture, rectex, 0f, 0f, 0f, 0f, 1f, 1f);
        }, provider, Color4.White);
        var left = img.GetPixel(0, 0);
        Assert.AreEqual(255, left.R);
        Assert.AreEqual(0, left.G);
        var right = img.GetPixel(3, 0);
        Assert.AreEqual(0, right.R);
        Assert.AreEqual(255, right.G);
    }

    /// <summary>Glyph mode samples coverage.</summary>
    [Test]
    public void GlyphModeSamplesCoverage()
    {
        byte[] data = { 255, 0, 0, 255 };
        var tex = RasterTexture.Coverage(data, 2, 2);
        var provider = new RasterTestHelpers.FixedTextures(_ => tex);
        var rectex = TextureRef.GlyphPage(0);
        var img = RasterTestHelpers.RenderSingle(2, 2, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 2, 2, 1, 1, 1, 1, new Color4(0f, 0f, 0f, 1f), PaintMode.Glyph, rectex, 0f, 0f, 0f, 0f, 1f, 1f);
        }, provider, Color4.White);
        Assert.AreEqual(0, img.GetPixel(0, 0).R);
        Assert.AreEqual(255, img.GetPixel(1, 0).R);
    }

    /// <summary>Texture batch without texture draws nothing.</summary>
    [Test]
    public void TextureBatchWithoutTextureDrawsNothing()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 8, 8, 4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f), PaintMode.Texture, TextureRef.Image("missing", false, false));
        }, null, Color4.White);
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
            Assert.AreEqual(255, img.GetPixel(x, y).G);
    }

    /// <summary>Glyph batch without texture draws nothing.</summary>
    [Test]
    public void GlyphBatchWithoutTextureDrawsNothing()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 8, 8, 4, 4, 4, 4, new Color4(0f, 0f, 0f, 1f), PaintMode.Glyph, TextureRef.GlyphPage(0));
        }, null, Color4.White);
        Assert.AreEqual(255, img.GetPixel(4, 4).R);
    }

    /// <summary>Triangles outside batches are not drawn.</summary>
    [Test]
    public void TrianglesOutsideBatchesAreNotDrawn()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            RasterTestHelpers.AddQuad(list, 0, 0, 4, 8, 2, 4, 2, 4, new Color4(1f, 0f, 0f, 1f));
            // Direct indices with no batch: red quad pushed without UseTexture/AddTriangle batching is impossible
            // through the list API, so instead verify an empty batch list draws nothing at all.
        }, null, Color4.White);
        Assert.AreEqual(0, img.GetPixel(2, 4).G);
        var empty = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            var v = RasterTestHelpers.SolidVertex(0, 0, -4, -4, 4, 4, new Color4(1f, 0f, 0f, 1f));
            int a = list.AddVertex(v);
            int b = list.AddVertex(RasterTestHelpers.SolidVertex(8, 0, 4, -4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            int c = list.AddVertex(RasterTestHelpers.SolidVertex(8, 8, 4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            list.SetIndexAt(0, a); list.SetIndexAt(1, b); list.SetIndexAt(2, c);
        }, null, Color4.White);
        Assert.AreEqual(255, empty.GetPixel(4, 4).G);
    }

    /// <summary>Fill rule covers expected pixels.</summary>
    [TestCase(0.5f, 4.5f, 0, 3)]
    public void FillRuleCoversExpectedPixels(float x0, float x1, int first, int last)
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            // Quad spanning x0..x1, y 0..8; LX spans the same so coverage is 1 inside the geometric quad.
            float hx = (x1 - x0) / 2f;
            RasterTestHelpers.AddQuad(list, x0, 0, x1, 8, (x0 + x1) / 2f, 4, hx, 4, new Color4(1f, 0f, 0f, 1f));
        }, null, Color4.White);
        // Geometric coverage is pixels first..last; the first/last can sit on the half-pixel ramp (G=128).
        for (int x = first; x <= last; x++)
            Assert.Less(img.GetPixel(x, 4).G, 255, $"x={x} painted");
        if (first > 0) Assert.AreEqual(255, img.GetPixel(first - 1, 4).G);
        Assert.AreEqual(255, img.GetPixel(last + 1, 4).G);
    }

    /// <summary>Fill rule reversed winding same coverage.</summary>
    [Test]
    public void FillRuleReversedWindingSameCoverage()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            float hx = 2f;
            var tl = RasterTestHelpers.SolidVertex(0.5f, 0, -hx, -4, hx, 4, new Color4(1f, 0f, 0f, 1f));
            var tr = RasterTestHelpers.SolidVertex(4.5f, 0, hx, -4, hx, 4, new Color4(1f, 0f, 0f, 1f));
            var br = RasterTestHelpers.SolidVertex(4.5f, 8, hx, 4, hx, 4, new Color4(1f, 0f, 0f, 1f));
            var bl = RasterTestHelpers.SolidVertex(0.5f, 8, -hx, 4, hx, 4, new Color4(1f, 0f, 0f, 1f));
            int a = list.AddVertex(tl);
            int b = list.AddVertex(tr);
            int c = list.AddVertex(br);
            int d = list.AddVertex(bl);
            list.AddTriangle(a, c, b);
            list.AddTriangle(a, d, c);
        }, null, Color4.White);
        for (int x = 0; x <= 3; x++)
            Assert.Less(img.GetPixel(x, 4).G, 255, $"x={x}");
        Assert.AreEqual(255, img.GetPixel(4, 4).G);
    }

    /// <summary>Non finite vertex skips triangle.</summary>
    [Test]
    public void NonFiniteVertexSkipsTriangle()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            var a = list.AddVertex(RasterTestHelpers.SolidVertex(float.NaN, 0, -4, -4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            var b = list.AddVertex(RasterTestHelpers.SolidVertex(8, 0, 4, -4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            var c = list.AddVertex(RasterTestHelpers.SolidVertex(8, 8, 4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            list.AddTriangle(a, b, c);
        }, null, Color4.White);
        Assert.AreEqual(255, img.GetPixel(4, 4).G);
    }

    /// <summary>Huge coordinates still draw.</summary>
    [Test]
    public void HugeCoordinatesStillDraw()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            var a = list.AddVertex(RasterTestHelpers.SolidVertex(-1e9f, -1e9f, -1e9f, -1e9f, 1e9f, 1e9f, new Color4(1f, 0f, 0f, 1f)));
            var b = list.AddVertex(RasterTestHelpers.SolidVertex(1e9f, -1e9f, 1e9f, -1e9f, 1e9f, 1e9f, new Color4(1f, 0f, 0f, 1f)));
            var c = list.AddVertex(RasterTestHelpers.SolidVertex(1e9f, 1e9f, 1e9f, 1e9f, 1e9f, 1e9f, new Color4(1f, 0f, 0f, 1f)));
            list.AddTriangle(a, b, c);
        }, null, Color4.Black);
        Assert.AreEqual(255, img.GetPixel(4, 4).R);
    }

    /// <summary>Reversed winding still draws.</summary>
    [Test]
    public void ReversedWindingStillDraws()
    {
        var img = RasterTestHelpers.RenderSingle(8, 8, list =>
        {
            var a = list.AddVertex(RasterTestHelpers.SolidVertex(0, 0, -4, -4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            var b = list.AddVertex(RasterTestHelpers.SolidVertex(0, 8, -4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            var c = list.AddVertex(RasterTestHelpers.SolidVertex(8, 8, 4, 4, 4, 4, new Color4(1f, 0f, 0f, 1f)));
            list.AddTriangle(a, b, c);
        }, null, Color4.White);
        Assert.AreEqual(0, img.GetPixel(2, 6).G);
    }

    /// <summary>Performance smoke.</summary>
    [Test]
    public void PerformanceSmoke()
    {
        var list = new DisplayList();
        var color = new Color4(0.2f, 0.4f, 0.6f, 1f);
        for (int i = 0; i < 200; i++)
        {
            float y = i * 5f;
            if (y + 4 > 1080) break;
            RasterTestHelpers.AddQuad(list, 0, y, 1920, y + 4, 960, y + 2, 960, 2, color);
        }
        var img = new RasterImage(1920, 1080);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        SoftwareRasterizer.Render(list, null, img, Color4.White);
        sw.Stop();
        Assert.Less(sw.Elapsed.TotalSeconds, 5.0, "200 full-width quads must render in under 5 seconds");
    }
}
