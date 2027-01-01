using System;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Raster;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Pixel- and geometry-level system tests for today's features (larger tests, Ch. 9).</summary>
[TestFixture]
internal sealed class TodayRenderTests
{
    private static UiPage Open(string body, string css = "", int width = 400, int height = 300)
    {
        var loader = new MemoryLoader().Add("t.html",
            $"<!doctype html><html><head><title>t</title><meta name=viewport content='width={width},height={height}'><style>body{{margin:0}}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(width, height);
        page.Update(0);
        return page;
    }

    private static RasterImage Render(UiPage page, int width = 400, int height = 300, Color4? background = null)
    {
        var image = new RasterImage(width, height);
        SoftwareRasterizer.Render(page.DisplayList, null, image, background ?? Color4.Black);
        return image;
    }

    private static Element El(UiPage page, string id) => page.Document.GetElementById(id);

    [Test]
    public void GrayscaleFilterMakesColourGrey()
    {
        var filtered = Open("<div id=t style='width:40px;height:40px;background:#ff0000;filter:grayscale(1)'></div>");
        var plain = Open("<div id=t style='width:40px;height:40px;background:#ff0000'></div>");
        var filteredPixel = Render(filtered).GetPixel(20, 20);
        var plainPixel = Render(plain).GetPixel(20, 20);
        Assert.That(plainPixel.R, Is.EqualTo(255));
        Assert.That(filteredPixel.R, Is.EqualTo(filteredPixel.G).Within(3), "grey: R == G");
        Assert.That(filteredPixel.G, Is.EqualTo(filteredPixel.B).Within(3), "grey: G == B");
        Assert.That(filteredPixel.R, Is.LessThan(255), "luminance of red is below 255");
    }

    [Test]
    public void BrightnessScalesColour()
    {
        var page = Open("<div style='width:40px;height:40px;background:#808080;filter:brightness(0.5)'></div>");
        var pixel = Render(page).GetPixel(20, 20);
        Assert.That(pixel.R, Is.EqualTo(64).Within(3));
    }

    [Test]
    public void SvgShapesRasterizeAtExpectedPlaces()
    {
        var page = Open("<svg viewBox='0 0 100 50' width='100' height='50'><rect x='5' y='5' width='40' height='40' fill='#0000ff'/><circle cx='75' cy='25' r='20' fill='#00ff00'/></svg>");
        var image = Render(page);
        var rectPixel = image.GetPixel(20, 20);
        Assert.That(rectPixel.B, Is.EqualTo(255));
        Assert.That(rectPixel.R, Is.EqualTo(0));
        var circlePixel = image.GetPixel(75, 25);
        Assert.That(circlePixel.G, Is.EqualTo(255));
        var emptyPixel = image.GetPixel(95, 5);
        Assert.That(emptyPixel.G, Is.EqualTo(0), "outside both shapes stays backdrop");
    }

    [Test]
    public void TableCellsSitInSharedColumns()
    {
        var page = Open("<table><tr><td id=c1>Short</td><td id=c2>x</td></tr><tr><td id=c3>A much longer cell</td><td id=c4>y</td></tr></table>");
        var first = El(page, "c1").GetBox();
        var secondRow = El(page, "c3").GetBox();
        var secondColumn = El(page, "c2").GetBox();
        Assert.That(first, Is.Not.Null);
        Assert.That(secondRow, Is.Not.Null);
        Assert.That(secondRow.Y, Is.GreaterThan(first.Y));
        Assert.That(secondColumn.X, Is.GreaterThan(first.X));
        // Same column, both rows: the second-row cell in column 1 starts where the first-row one does.
        var secondColumnRow2 = El(page, "c4").GetBox();
        Assert.That(secondColumnRow2, Is.Not.Null);
        Assert.That(secondColumnRow2.X, Is.EqualTo(secondColumn.X).Within(0.6f), "columns align across rows");
        Assert.That(secondColumn.X, Is.GreaterThan(first.X + 80f), "first column sized by the longer cell");
        Assert.That(secondRow.X, Is.EqualTo(first.X).Within(0.6f), "same column, same x");
    }

    [Test]
    public void GridAreasPlaceChildren()
    {
        var page = Open("<div id=g style='display:grid;grid-template-columns:50px 50px;grid-template-rows:20px 20px;grid-template-areas:\"a b\" \"a c\"'>"
            + "<div id=i1 style='grid-area:a'></div><div id=i2 style='grid-area:b'></div><div id=i3 style='grid-area:c'></div></div>");
        var a = El(page, "i1").GetBox();
        var b = El(page, "i2").GetBox();
        var c = El(page, "i3").GetBox();
        Assert.That(a, Is.Not.Null.And.Not.Null);
        Assert.That(a.Height, Is.EqualTo(40f).Within(0.6f), "area a spans two rows");
        Assert.That(b.X, Is.GreaterThan(a.X));
        Assert.That(c.Y, Is.GreaterThan(b.Y));
        Assert.That(c.X, Is.EqualTo(b.X).Within(0.6f));
    }

    [Test]
    public void StickyHeaderStaysPinnedWhileScrolling()
    {
        var page = Open("<div id=sc style='height:100px;overflow-y:auto'><div id=hd style='position:sticky;top:0;height:20px'>H</div>"
            + "<div style='height:300px'></div><div id=ft style='height:20px'>F</div></div>");
        var scroller = El(page, "sc");
        var header = El(page, "hd");
        var headerBox = header.GetBox();
        var scrollerBox = scroller.GetBox();
        Assert.That(headerBox, Is.Not.Null);
        Assert.That(scrollerBox, Is.Not.Null);
        float headerY = headerBox.Y;
        page.ScrollTo(scroller, 0f, 120f);
        page.Update(0.1);
        Assert.That(headerBox.Y, Is.EqualTo(scrollerBox.Y).Within(1f), "header pinned at the top of the viewport while scrolling");
        Assert.That(headerY, Is.EqualTo(scrollerBox.Y).Within(1f));
    }

    [Test]
    public void DashedBorderPaintsSegmentsNotAFullRing()
    {
        var dashed = Open("<div style='width:60px;height:60px;border:4px dashed #ff0000'></div>");
        var solid = Open("<div style='width:60px;height:60px;border:4px solid #ff0000'></div>");
        var dashedImage = Render(dashed);
        var solidImage = Render(solid);
        Assert.That(solidImage.GetPixel(30, 2).R, Is.EqualTo(255), "solid top border is continuous");
        Assert.That(solidImage.GetPixel(18, 2).R, Is.EqualTo(255));
        // 60px side, 12px dashes centred: dashes at 0-12, 24-36, 48-60, so x=18 falls in a gap.
        Assert.That(dashedImage.GetPixel(18, 2).R, Is.LessThan(255), "dashed top border has gaps between dashes");
        Assert.That(dashedImage.GetPixel(6, 2).R, Is.EqualTo(255), "first dash is painted");
    }

    [Test]
    public void ClipPathCircleCutsCorners()
    {
        var page = Open("<div style='width:60px;height:60px;background:#ff0000;clip-path:circle(50% at 50% 50%)'></div>");
        var image = Render(page);
        Assert.That(image.GetPixel(30, 30).R, Is.EqualTo(255), "centre is inside");
        Assert.That(image.GetPixel(2, 2).R, Is.EqualTo(0), "corner is cut away");
    }

    [Test]
    public void RtlFlexReversesMainAxis()
    {
        var page = Open("<div id=f style='display:flex;direction:rtl;width:200px'><div id=a style='width:50px;height:10px'></div><div id=b style='width:50px;height:10px'></div></div>");
        var a = El(page, "a").GetBox();
        var b = El(page, "b").GetBox();
        Assert.That(a, Is.Not.Null);
        Assert.That(b, Is.Not.Null);
        Assert.That(a.X, Is.GreaterThan(b.X), "in RTL the first item sits to the right");
    }
}
