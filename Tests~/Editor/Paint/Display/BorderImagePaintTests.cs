using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Border images as pixels. The picture is 12 x 12 in nine flat 4 x 4 fields: corners red, sides green, middle blue.</summary>
internal sealed class BorderImagePaintTests
{
    private const int Size = 100;
    private static readonly (byte, byte, byte) Red = (255, 0, 0), Green = (0, 255, 0), Blue = (0, 0, 255), White = (255, 255, 255), Black = (0, 0, 0);

    /// <summary>Loads a page with one div (id b) at 20, 20 of 60 x 40 px.</summary>
    private static (UiPage Page, DisplayTestHelpers.FixedImages Images) Open(string style, float scale = 1f)
    {
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["f.png"] = images.Sizes["runtime:f"] = images.Sizes["other.png"] = (12f, 12f);
        string html = $"<!doctype html><title>t</title><meta name=viewport content='width={Size}, height={Size}'><style>body {{ margin: 0 }} "
            + $"#b {{ box-sizing: border-box; position: absolute; left: 20px; top: 20px; width: 60px; height: 40px; border: 10px solid #000; {style} }}</style><div id=b></div>";
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), images);
        page.SetViewport((int)(Size * scale), (int)(Size * scale));
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items);
        return (page, images);
    }

    private static RasterImage Render(UiPage page, float scale = 1f)
    {
        var context = new PaintContext { Atlas = page.Atlas, Baked = page.Baked, Scale = scale };
        var textures = new DisplayTestHelpers.TestTextures(context, static t => t.Kind == TextureKind.Image ? Picture(t) : default);
        return DisplayTestHelpers.Render(page.DisplayList, (int)(Size * scale), (int)(Size * scale), textures);
    }

    /// <summary>other.png is the same picture with black sides.</summary>
    private static RasterTexture Picture(TextureRef reference)
    {
        var image = new RasterImage(12, 12);
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
            {
                bool isMiddleX = x is >= 4 and < 8, isMiddleY = y is >= 4 and < 8;
                var (r, g, b) = isMiddleX && isMiddleY ? Blue : isMiddleX || isMiddleY ? reference.Address == "other.png" ? Black : Green : Red;
                image.SetPixel(x, y, r, g, b, 255);
            }
        return RasterTexture.Rgba((byte[])image.Rgba, 12, 12, reference.Repeat, reference.Pixelated);
    }

    private static (byte, byte, byte) At(RasterImage image, int x, int y)
    {
        var (r, g, b, _) = image.GetPixel(x, y);
        return (r, g, b);
    }

    [TestCase("url(f.png)")]
    [TestCase("url(runtime:f)")]
    public void NineSlicesReplaceTheBorder(string url)
    {
        var image = Render(Open($"border-image: {url} 4").Page);
        Assert.AreEqual(Red, At(image, 20, 20), "first pixel of the corner");
        Assert.AreEqual(Red, At(image, 29, 29));
        Assert.AreEqual(Red, At(image, 79, 59));
        Assert.AreEqual(Green, At(image, 30, 20), "first pixel of the top side");
        Assert.AreEqual(Green, At(image, 69, 29));
        Assert.AreEqual(Green, At(image, 20, 40));
        Assert.AreEqual(White, At(image, 50, 40), "the middle needs fill");
        Assert.AreEqual(White, At(image, 30, 30));
        Assert.AreEqual(White, At(image, 19, 20));
        Assert.AreEqual(Blue, At(Render(Open($"border-image: {url} 4 fill").Page), 30, 30));
    }

    [Test] public void TheNormalBorderStaysWhileThePictureIsMissing()
        => Assert.AreEqual(Black, At(Render(Open("border-image: url(missing.png) 4").Page), 22, 22));

    [Test] public void BorderAfterItRemovesThePicture()
        => Assert.AreEqual(Black, At(Render(Open("border-image: url(f.png) 4; border: 10px solid #000").Page), 22, 22));

    [Test] public void RoundCornersDoNotCutIt()
        => Assert.AreEqual(Red, At(Render(Open("border-image: url(f.png) 4; border-radius: 20px").Page), 20, 20));

    [Test] public void OutsetMovesItOutWithoutMovingTheContent()
    {
        var (page, _) = Open("border-image: url(f.png) 4 / 5px / 8px");
        var image = Render(page);
        Assert.AreEqual(Red, At(image, 12, 12));
        Assert.AreEqual(White, At(image, 11, 12));
        Assert.AreEqual(White, At(image, 17, 17));
        Assert.AreEqual((60f, 40f), (page.RootBox.Children[0].Children[0].Width, page.RootBox.Children[0].Children[0].Height));
    }

    /// <summary>A length as width needs no border style, as in browsers.</summary>
    [Test] public void ItShowsWithoutABorderStyle()
        => Assert.AreEqual(Red, At(Render(Open("border: 0; border-image: url(f.png) 4 / 10px").Page), 20, 20));

    [Test] public void SidesThatDoNotFitGetThinnerTogether()
    {
        // 80 + 80 px do not fit into 60 x 40, so all are drawn at a quarter: 20 px.
        var image = Render(Open("border-image: url(f.png) 4 / 80px").Page);
        Assert.AreEqual(Red, At(image, 39, 39));
        Assert.AreEqual(Green, At(image, 40, 39));
        Assert.AreEqual(Green, At(image, 59, 40));
        Assert.AreEqual(Red, At(image, 60, 40));
    }

    [Test] public void SlicesLargerThanThePictureShowAllOfItInEachCorner()
    {
        var image = Render(Open("border-image: url(f.png) 500 / 12px").Page);
        Assert.AreEqual(Red, At(image, 21, 21));
        Assert.AreEqual(Blue, At(image, 26, 26));
        Assert.AreEqual(Red, At(image, 31, 31));
        Assert.AreEqual(White, At(image, 50, 22), "nothing is left for the sides");
    }

    [Test] public void SpaceLeavesGapsBetweenWholeTiles()
    {
        // The top side is 40 px long and a tile is 4 / 4 * 12 = 12 px: three tiles and four gaps of 1 px.
        var image = Render(Open("border-image: url(f.png) 4 / 12px space; width: 64px").Page);
        Assert.AreEqual(White, At(image, 32, 25));
        Assert.AreEqual(Green, At(image, 33, 25));
        Assert.AreEqual(Green, At(image, 44, 25));
        Assert.AreEqual(White, At(image, 45, 25));
    }

    [Test] public void AGradientCoversTheWholeFrame()
    {
        var image = Render(Open("border-image: linear-gradient(90deg, #f00 50%, #00f 50%) 10").Page);
        Assert.AreEqual(Red, At(image, 22, 40));
        Assert.AreEqual(Red, At(image, 45, 22));
        Assert.AreEqual(Blue, At(image, 55, 22));
        Assert.AreEqual(White, At(image, 40, 40));
    }

    /// <summary>
    /// All fields have full green or red or blue, so a pixel inside the frame whose channels do not add up to 255 lets the white
    /// page through (or was drawn twice, with opacity). This holds at any scale and rotation, and for every way to repeat.
    /// </summary>
    [Test] public void ThereAreNoSeams([Values("stretch", "repeat", "round")] string repeat, [Values("", "rotate: 17deg;", "scale: 1.013;", "opacity: .5;")] string extra,
        [Values(1f, 1.5f, 1.337f)] float scale, [Values("auto", "pixelated")] string rendering)
    {
        var (page, _) = Open($"left: 20.3px; border-image: url(f.png) 4 fill {repeat}; image-rendering: {rendering}; {extra}", scale);
        var image = Render(page, scale);
        int expected = extra.StartsWith("opacity", System.StringComparison.Ordinal) ? 510 : 255;
        for (int y = (int)(26 * scale); y < (int)(54 * scale); y++)
            for (int x = (int)(33 * scale); x < (int)(67 * scale); x++)
            {
                var (r, g, b) = At(image, x, y);
                Assert.AreEqual(expected, r + g + b, 4, $"{x},{y}: {r} {g} {b}");
            }
    }

    /// <summary>Enlarged ten times, the sampler would mix red into the ends of a side if it saw past the cut.</summary>
    [Test] public void ColoursDoNotRunFromOneSliceIntoTheNext([Values("stretch", "repeat", "round")] string repeat)
    {
        var image = Render(Open($"border-width: 16px; border-image: url(f.png) 4 {repeat}").Page);
        for (int x = 20; x < 80; x++) Assert.AreEqual(x is < 36 or >= 64 ? Red : Green, At(image, x, 28), $"x = {x}");
    }

    [Test] public void AClipCutsIt()
        => Assert.AreEqual(White, At(Render(Open("border-image: url(f.png) 4; clip-path: polygon(50% 0, 100% 0, 100% 100%, 50% 100%)").Page), 22, 22));

    [TestCase("width: 0; height: 0; border-width: 0; border-image: url(f.png) 4 fill / 10px")]
    [TestCase("border-image: url(f.png) 0 fill round")]
    [TestCase("border-image: url(f.png) 4 / 0")]
    [TestCase("border-image: url(f.png) 4 fill / 1e30px / 1e30px round")]
    [TestCase("border-image: url(f.png) 4 fill / 0.0001px repeat; width: 90000px")]
    [TestCase("transform: scale(0); border-image: url(f.png) 4 fill")]
    public void ExtremeValuesStayFiniteAndSmall(string style)
    {
        var list = Open(style).Page.DisplayList;
        Assert.Less(list.VertexCount, 200000);
        for (int i = 0; i < list.VertexCount; i++) Assert.IsTrue(float.IsFinite(list.Vertices[i].X) && float.IsFinite(list.Vertices[i].U));
    }

    /// <summary>The second frame follows a new size, a new picture of the same size, and a picture that arrives late.</summary>
    [Test] public void TheNextFrameFollowsEveryChange()
    {
        var (page, images) = Open("border-image: url(f.png) 4");
        var div = page.Get("b");
        int version = page.DisplayList.Version, vertices = page.DisplayList.VertexCount;
        Assert.IsFalse(page.Update(0.1), "nothing changed");

        div.SetStyle("border-image-source", "url(other.png)");
        Assert.IsTrue(page.Update(0.2));
        Assert.AreEqual(vertices, page.DisplayList.VertexCount);
        Assert.AreNotEqual(version, page.DisplayList.Version);
        Assert.AreEqual(Black, At(Render(page), 50, 25));

        div.SetStyle("width", "40px");
        Assert.IsTrue(page.Update(0.3));
        var image = Render(page);
        Assert.AreEqual(Red, At(image, 59, 20));
        Assert.AreEqual(White, At(image, 60, 20));

        div.SetStyle("border-image", "url(late.png) 4");
        page.Update(0.4);
        Assert.AreEqual(Black, At(Render(page), 22, 22));
        images.Sizes["late.png"] = (12f, 12f);
        div.SetStyle("left", "21px");
        page.Update(0.5);
        Assert.AreEqual(Red, At(Render(page), 22, 22));
    }

    [Test] public void AGradientIsBakedAgainForANewSizeOnly()
    {
        var (page, _) = Open("border-image: linear-gradient(90deg, #f00, #00f) 10");
        int Id() => page.DisplayList.Batches[^1].Texture.Id;
        int id = Id();
        page.Get("b").SetStyle("left", "30px");
        page.Update(0.1);
        Assert.AreEqual(id, Id());
        page.Get("b").SetStyle("width", "50px");
        page.Update(0.2);
        Assert.AreNotEqual(id, Id());
    }

    /// <summary>The example page finds its picture through the same loader as the game and the tool.</summary>
    [Test] public void TheExamplePageShowsItsPicture()
    {
        var loader = new FolderLoader(System.IO.Path.Combine(HtmlUi.Tests.Conformance.BrowserPage.Folder, "../../../../Documentation~/examples"));
        var page = UiPage.Load("panel-frames.html", loader, new HtmlUi.Cli.FolderImages(loader));
        page.SetViewport(1366, 768);
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items);
        Assert.IsTrue(page.DisplayList.Batches.Any(static b => b.Texture.Address == "panel-frame.png"));
    }
}
