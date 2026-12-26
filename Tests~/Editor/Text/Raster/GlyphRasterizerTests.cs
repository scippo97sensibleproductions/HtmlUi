using System;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Text.Raster;

/// <summary>Exact-area coverage, winding and bearing checks for the glyph rasteriser.</summary>
[TestFixture]
public class GlyphRasterizerTests
{
    /// <summary>Rasterizer under test (reuses its buffer).</summary>
    private readonly GlyphRasterizer _rasterizer = new();

    private static GlyphPoint P(float x, float y, bool on = true) => new() { X = x, Y = y, OnCurve = on };

    /// <summary>Square.</summary>
    private static GlyphOutline Square(float x0, float y0, float x1, float y1, bool reverse = false)
    {
        GlyphPoint[] c = reverse
            ? new[] { P(x0, y0), P(x0, y1), P(x1, y1), P(x1, y0) }
            : new[] { P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1) };
        return new GlyphOutline { Contours = [c] };
    }

    /// <summary>Total coverage.</summary>
    private static double TotalCoverage(GlyphBitmap bmp)
    {
        double sum = 0;
        foreach (byte b in bmp.Coverage) sum += b / 255.0;
        return sum;
    }

    private static byte Cov(GlyphBitmap bmp, int x, int y) => bmp.Coverage[y * bmp.Width + x];

    /// <summary>Aligned square has exact coverage.</summary>
    [Test]
    public void AlignedSquareHasExactCoverage()
    {
        var bmp = _rasterizer.Rasterize(Square(0, 0, 1, 1), 10f, 0f);
        Assert.AreEqual(10, bmp.Width);
        Assert.AreEqual(10, bmp.Height);
        Assert.AreEqual(255, Cov(bmp, 5, 5));
        Assert.AreEqual(100.0, TotalCoverage(bmp), 0.01);
    }

    /// <summary>Fractional square edge coverage is exact.</summary>
    [Test]
    public void FractionalSquareEdgeCoverageIsExact()
    {
        // Half-pixel offset: edge columns are 50% covered.
        var bmp = _rasterizer.Rasterize(Square(0.05f, 0f, 0.15f, 0.1f), 10f, 0f);
        // x in [0.5,1.5] px, y in [0,1] px tall -> 1x1 bitmap-ish; width spans 2 px.
        Assert.AreEqual(2, bmp.Width);
        Assert.AreEqual(1, bmp.Height);
        Assert.AreEqual(128, Cov(bmp, 0, 0));
        Assert.AreEqual(128, Cov(bmp, 1, 0));
    }

    /// <summary>Square with opposite winding hole is empty inside.</summary>
    [Test]
    public void SquareWithOppositeWindingHoleIsEmptyInside()
    {
        var outer = new[] { P(0f, 0f), P(1f, 0f), P(1f, 1f), P(0f, 1f) };
        var hole = new[] { P(0.25f, 0.25f), P(0.25f, 0.75f), P(0.75f, 0.75f), P(0.75f, 0.25f) };
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = [outer, hole] }, 10f, 0f);
        Assert.AreEqual(0, Cov(bmp, 5, 5)); // centre, inside hole (y down row 5 = em y 0.5)
        Assert.AreEqual(255, Cov(bmp, 1, 1)); // ring area
    }

    /// <summary>Overlapping same winding contours clamp to one.</summary>
    [Test]
    public void OverlappingSameWindingContoursClampToOne()
    {
        var a = new[] { P(0f, 0f), P(0.8f, 0f), P(0.8f, 0.8f), P(0f, 0.8f) };
        var b = new[] { P(0.2f, 0.2f), P(1f, 0.2f), P(1f, 1f), P(0.2f, 1f) };
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = [a, b] }, 10f, 0f);
        Assert.AreEqual(255, Cov(bmp, 5, 5)); // overlap of both, winding 2 clamps to 1
    }

    /// <summary>Left and top are offsets from baseline.</summary>
    [Test]
    public void LeftAndTopAreOffsetsFromBaseline()
    {
        // Square from x=0.1..0.5 em, y=0.2..0.7 em (above baseline). At 10px: x 1..5, top = -7.
        var bmp = _rasterizer.Rasterize(Square(0.1f, 0.2f, 0.5f, 0.7f), 10f, 0f);
        Assert.AreEqual(1, bmp.Left);
        Assert.AreEqual(-7, bmp.Top);
        Assert.AreEqual(4, bmp.Width);
        Assert.AreEqual(5, bmp.Height);
    }

    /// <summary>Subpixel x shifts coverage right.</summary>
    [Test]
    public void SubpixelXShiftsCoverageRight()
    {
        var o = Square(0f, 0f, 0.2f, 0.2f);
        var a = _rasterizer.Rasterize(o, 10f, 0f);
        var b = _rasterizer.Rasterize(o, 10f, 0.5f);
        Assert.AreEqual(2, a.Width);
        Assert.AreEqual(3, b.Width);
        Assert.AreEqual(255, Cov(a, 0, 0)); // aligned: full
        // Shifted by half px: first and last columns half covered.
        Assert.AreEqual(128, Cov(b, 0, 0));
        Assert.AreEqual(128, Cov(b, 2, 0));
        Assert.AreEqual(255, Cov(b, 1, 0));
    }

    /// <summary>No curves yields empty bitmap.</summary>
    [Test]
    public void NoCurvesYieldsEmptyBitmap()
    {
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = [] }, 16f, 0f);
        Assert.AreEqual(0, bmp.Width);
        Assert.AreEqual(0, bmp.Height);
        Assert.AreEqual(0, bmp.Coverage.Length);
        var nullBmp = _rasterizer.Rasterize(null, 16f, 0f);
        Assert.AreEqual(0, nullBmp.Width);
    }

    /// <summary>Triangle coverage matches analytic area.</summary>
    [Test]
    public void TriangleCoverageMatchesAnalyticArea()
    {
        // Right triangle legs 1em at 100px: area = 5000 px^2.
        var tri = new GlyphOutline { Contours = [new[] { P(0f, 0f), P(1f, 0f), P(0f, 1f) }] };
        var bmp = _rasterizer.Rasterize(tri, 100f, 0f);
        double total = TotalCoverage(bmp);
        Assert.That(Math.Abs(total - 5000.0) / 5000.0, Is.LessThan(0.005), $"triangle coverage {total}");
    }

    /// <summary>Quadratic circle coverage matches analytic area.</summary>
    [Test]
    public void QuadraticCircleCoverageMatchesAnalyticArea()
    {
        // Circle radius 0.5em from 8 quadratics of 45deg each; control distance
        // k*r with k = tan(pi/16)/... chosen so each arc midpoint lies on the
        // circle. Eight arcs keep the radial error far below the 0.5% area bound.
        const float r = 0.5f;
        var pts = new GlyphPoint[16];
        const int arcs = 8;
        for (int i = 0; i < arcs; i++)
        {
            double a0 = i * Math.PI * 2.0 / arcs;
            double a1 = (i + 1) * Math.PI * 2.0 / arcs;
            double am = 0.5 * (a0 + a1);
            // Control at intersection of endpoint tangents-ish: place at radius
            // r/cos(half-arc) along the mid-angle, scaled so the Bezier midpoint
            // (0.25*P0 + 0.5*C + 0.25*P1) lands on the circle.
            double half = (a1 - a0) * 0.5;
            double R = r * (2.0 - Math.Cos(half));
            pts[2 * i] = P((float)(r * Math.Cos(a0)), (float)(r * Math.Sin(a0)));
            pts[2 * i + 1] = P((float)(R * Math.Cos(am)), (float)(R * Math.Sin(am)), false);
        }
        GlyphPoint[][] contour = [pts];
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = contour }, 200f, 0f);
        double expected = Math.PI * 100.0 * 100.0; // radius 100px
        double total = TotalCoverage(bmp);
        Assert.That(Math.Abs(total - expected) / expected, Is.LessThan(0.005), $"circle coverage {total} vs {expected}");
    }

    /// <summary>Implied on curve between off curve points.</summary>
    [Test]
    public void ImpliedOnCurveBetweenOffCurvePoints()
    {
        // Contour starts off-curve with off-curve end: start is implied midpoint.
        // Points: off(0,0) on(1,0) off(1,1) off(0,1) -> shape is a rounded square-ish blob.
        var contour = new[]
        {
            P(0f, 0f, false), P(1f, 0f), P(1f, 1f, false), P(0f, 1f, false),
        };
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = [contour] }, 20f, 0f);
        Assert.Greater(bmp.Width, 0);
        Assert.Greater(bmp.Height, 0);
        Assert.AreEqual(255, Cov(bmp, bmp.Width / 2, bmp.Height / 2));
    }

    /// <summary>Contour starting off curve uses last on curve as start.</summary>
    [Test]
    public void ContourStartingOffCurveUsesLastOnCurveAsStart()
    {
        // First point off, last on: contour starts at last point.
        var contour = new[]
        {
            P(0.5f, 1f, false), P(1f, 0f), P(0f, 0f), P(0f, 1f), P(1f, 1f),
            // last on (1,1); start = (1,1); quad control (0.5,1) to (1,0)...
        };
        var bmp = _rasterizer.Rasterize(new GlyphOutline { Contours = [contour] }, 20f, 0f);
        Assert.Greater(TotalCoverage(bmp), 100.0);
    }

    /// <summary>Rasterizer reuses buffer across calls.</summary>
    [Test]
    public void RasterizerReusesBufferAcrossCalls()
    {
        var first = _rasterizer.Rasterize(Square(0f, 0f, 1f, 1f), 10f, 0f);
        Assert.AreEqual(100.0, TotalCoverage(first), 0.01);
        var second = _rasterizer.Rasterize(Square(0f, 0f, 0.5f, 0.5f), 10f, 0f);
        Assert.AreEqual(25.0, TotalCoverage(second), 0.01);
        // First bitmap is a snapshot: re-rasterising must not corrupt it.
        Assert.AreEqual(100.0, TotalCoverage(first), 0.01);
    }

    /// <summary>Degenerate and bad inputs yield empty.</summary>
    [Test]
    public void DegenerateAndBadInputsYieldEmpty()
    {
        Assert.AreEqual(0, _rasterizer.Rasterize(Square(0f, 0f, 0f, 1f), 10f, 0f).Width);
        Assert.AreEqual(0, _rasterizer.Rasterize(Square(0f, 0f, 1f, 1f), 0f, 0f).Width);
        var bad = new GlyphOutline { Contours = [new[] { P(float.NaN, 0f), P(1f, 0f), P(1f, 1f) }] };
        Assert.AreEqual(0, _rasterizer.Rasterize(bad, 10f, 0f).Width);
    }

    /// <summary>Non finite point yields empty bitmap.</summary>
    [Test]
    public void NonFinitePointYieldsEmptyBitmap()
    {
        var o = Square(0f, 0f, 1f, 1f);
        o.Contours[0][1] = P(float.PositiveInfinity, 0f);
        Assert.AreEqual(0, _rasterizer.Rasterize(o, 16f, 0f).Width);
    }

    /// <summary>Square at origin keeps exact area at every size and phase.</summary>
    [Test]
    public void SquareAtOriginKeepsExactAreaAtEverySizeAndPhase()
    {
        // Edges landing a hair west of a cell border must not lose the first column.
        float[] sizes = [7f, 10f, 16f, 20f, 33.3f, 48f, 100f];
        float[] phases = [0f, 0.0000001f, 0.25f, 0.5f, 0.75f];
        foreach (float size in sizes)
        foreach (float phase in phases)
        {
            var o = Square(0f, 0f, 0.6f, 0.8f);
            var bmp = _rasterizer.Rasterize(o, size, phase);
            double expected = 0.6 * size * (0.8 * size);
            Assert.AreEqual(expected, TotalCoverage(bmp), 1.0, $"size {size} phase {phase}");
        }
    }

    /// <summary>Slanted edges keep exact area near borders.</summary>
    [Test]
    public void SlantedEdgesKeepExactAreaNearBorders()
    {
        var tri = new GlyphOutline { Contours = [new[] { P(0f, 0f), P(1f, 0f), P(0f, 1f) }] };
        foreach (float phase in new[] { 0f, 0.0000001f, 0.25f, 0.5f, 0.75f })
        {
            var bmp = _rasterizer.Rasterize(tri, 48f, phase);
            Assert.AreEqual(0.5 * 48 * 48, TotalCoverage(bmp), 1.0, $"phase {phase}");
        }
    }
}
