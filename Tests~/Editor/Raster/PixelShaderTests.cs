using HtmlUi.Css;
using HtmlUi.Paint;
using HtmlUi.Raster;
using NUnit.Framework;

namespace HtmlUi.Tests.Raster;

/// <summary>Direct checks of the shading functions against the architecture contract formulas.</summary>
[TestFixture]
internal class PixelShaderTests
{
    static PaintVertex BaseVertex(PaintMode mode)
    {
        return new PaintVertex
        {
            X = 0f, Y = 0f,
            R = 1f, G = 0f, B = 0f, A = 1f,
            LX = 0f, LY = 0f, HX = 10f, HY = 10f,
            U = 0f, V = 0f, Mode = (float)mode, Blur = 0f,
            RTL = 0f, RTR = 0f, RBR = 0f, RBL = 0f,
            BT = 0f, BR = 0f, BB = 0f, BL = 0f,
            CX = 0f, CY = 0f, CHX = 1e6f, CHY = 1e6f,
            AX = 1f, AY = 1f, CAX = 1f, CAY = 1f,
        };
    }

    /// <summary>Normal cdf known values.</summary>
    [Test]
    public void NormalCdfKnownValues()
    {
        Assert.AreEqual(0.5, PixelShader.NormalCdf(0f), 1e-4);
        Assert.AreEqual(0.8413, PixelShader.NormalCdf(1f), 1e-3);
        Assert.AreEqual(0.1587, PixelShader.NormalCdf(-1f), 1e-3);
        Assert.AreEqual(0.9772, PixelShader.NormalCdf(2f), 1e-3);
    }

    /// <summary>Sd round rect inside is negative.</summary>
    [Test]
    public void SdRoundRectInsideIsNegative()
    {
        float sd = PixelShader.SdRoundRect(0f, 0f, 10f, 10f, 2f);
        Assert.Less(sd, 0f);
    }

    /// <summary>Solid centre is opaque red.</summary>
    [Test]
    public void SolidCentreIsOpaqueRed()
    {
        var v = BaseVertex(PaintMode.Solid);
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(1f, r, 1e-6);
        Assert.AreEqual(0f, g, 1e-6);
        Assert.AreEqual(1f, a, 1e-6);
    }

    /// <summary>Solid half covered edge is half.</summary>
    [Test]
    public void SolidHalfCoveredEdgeIsHalf()
    {
        var v = BaseVertex(PaintMode.Solid);
        v.LX = 10f; v.LY = 0f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0.5f, a, 1e-6);
    }

    /// <summary>Texture mode multiplies texel and vertex colour.</summary>
    [Test]
    public void TextureModeMultipliesTexelAndVertexColour()
    {
        var v = BaseVertex(PaintMode.Texture);
        v.R = 1f; v.G = 1f; v.B = 1f;
        PixelShader.Shade(v, new Color4(0f, 1f, 0f, 0.5f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0f, r, 1e-6);
        Assert.AreEqual(0.5f, g, 1e-6);
        Assert.AreEqual(0.5f, a, 1e-6);
    }

    /// <summary>Glyph mode uses coverage as alpha.</summary>
    [Test]
    public void GlyphModeUsesCoverageAsAlpha()
    {
        var v = BaseVertex(PaintMode.Glyph);
        PixelShader.Shade(v, new Color4(0.25f, 0f, 0f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0.25f, a, 1e-6);
        Assert.AreEqual(0.25f, r, 1e-6);
    }

    /// <summary>Premultiplied output scales rgb by alpha.</summary>
    [Test]
    public void PremultipliedOutputScalesRgbByAlpha()
    {
        var v = BaseVertex(PaintMode.Solid);
        v.A = 0.5f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0.5f, r, 1e-6);
        Assert.AreEqual(0.5f, a, 1e-6);
    }

    /// <summary>Clip zeroes outside.</summary>
    [Test]
    public void ClipZeroesOutside()
    {
        var v = BaseVertex(PaintMode.Solid);
        v.CHX = 50f; v.CHY = 50f;
        v.CX = 100f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0f, a, 1e-6);
    }

    /// <summary>Quadrant radius selects by sign.</summary>
    [Test]
    public void QuadrantRadiusSelectsBySign()
    {
        // Hand-computed from the contract quadrant rule.
        Assert.AreEqual(1f, PixelShader.QuadrantRadius(-1f, -1f, 1f, 2f, 3f, 4f));
        Assert.AreEqual(2f, PixelShader.QuadrantRadius(1f, -1f, 1f, 2f, 3f, 4f));
        Assert.AreEqual(3f, PixelShader.QuadrantRadius(1f, 1f, 1f, 2f, 3f, 4f));
        Assert.AreEqual(4f, PixelShader.QuadrantRadius(-1f, 1f, 1f, 2f, 3f, 4f));
        Assert.AreEqual(2f, PixelShader.QuadrantRadius(0f, -1f, 1f, 2f, 3f, 4f));
        Assert.AreEqual(3f, PixelShader.QuadrantRadius(0f, 0f, 1f, 2f, 3f, 4f));
    }

    /// <summary>Asymmetric radii shape corners differently.</summary>
    [Test]
    public void AsymmetricRadiiShapeCornersDifferently()
    {
        // Box half (10,10), only RTL=10, others 0. At L=(-9,-9) (TL corner):
        // sdRoundRect with r=10: q=(|−9|-(10-10), |−9|-(10-10))=(9,9); length=12.73; +min(max=9,0)... precise:
        // length(q+) - r = 12.728-10 = 2.728 outside -> coverage ~0.
        // At L=(9,-9) (TR corner, r=0): edge ramp = 0.5+(10-9)=1(clamped) * 1 = 1 -> fully covered.
        var v = BaseVertex(PaintMode.Solid);
        v.RTL = 10f;
        v.LX = -9f; v.LY = -9f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out float r, out float g, out float b, out float a);
        Assert.AreEqual(0f, a, 0.01);
        v.LX = 9f; v.LY = -9f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out r, out g, out b, out a);
        Assert.AreEqual(1f, a, 1e-6);
        v.LX = 9f; v.LY = 9f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out r, out g, out b, out a);
        Assert.AreEqual(1f, a, 1e-6);
        v.LX = -9f; v.LY = 9f;
        PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out r, out g, out b, out a);
        Assert.AreEqual(1f, a, 1e-6);
    }

    /// <summary>Degenerate box never throws.</summary>
    [Test]
    public void DegenerateBoxNeverThrows()
    {
        // Negative half-size used to trip Math.Clamp(max<min). Must shade to zero coverage safely.
        var v = BaseVertex(PaintMode.Solid);
        v.HX = -5f; v.HY = 10f; v.RTL = 8f;
        Assert.DoesNotThrow(() => PixelShader.Shade(v, new Color4(1f, 1f, 1f, 1f), out var r, out var g, out var b, out var a));
    }
}
