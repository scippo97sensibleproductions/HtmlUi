using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Tests.Engine;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Blurred text shadows: the picture, what is baked again, and how much memory they may take.</summary>
[TestFixture]
internal sealed class TextShadowPaintTests
{
    private const int Width = 300, Height = 160;

    /// <summary>Opens a page with one text at 60, 60.</summary>
    private static UiPage Open(string style, string text = "Glow", float scale = 1f)
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width={Width},height={Height}'>"
            + "<style>body { margin: 0 } #t { position: absolute; left: 60px; top: 50px; font-size: 40px; color: transparent; " + style + " }"
            + "@keyframes glow { from { text-shadow: 0 0 2px #000 } to { text-shadow: 0 0 30px #000 } }</style></head><body><div id=t>" + text + "</div></body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport((int)(Width * scale), (int)(Height * scale));
        page.Update(0);
        return page;
    }

    /// <summary>The darkness of every pixel over white, 0 to 1.</summary>
    private static float[] Ink(UiPage page, float scale = 1f)
    {
        int width = (int)(Width * scale), height = (int)(Height * scale);
        var image = new RasterImage(width, height);
        SoftwareRasterizer.Render(page.DisplayList, new DisplayTestHelpers.TestTextures(new PaintContext { Atlas = page.Atlas, Baked = page.Baked }), image, Color4.White);
        return Enumerable.Range(0, width * height).Select(i => 1f - image.Rgba[i * 4 + 1] / 255f).ToArray();
    }

    /// <summary>Plain two-pass gaussian over the finished picture, as slow and as simple as possible.</summary>
    private static float[] Gaussian(float[] ink, int width, float sigma)
    {
        int reach = (int)MathF.Ceiling(sigma * 5f), height = ink.Length / width;
        var weights = Enumerable.Range(-reach, 2 * reach + 1).Select(i => MathF.Exp(-i * i / (2f * sigma * sigma))).ToArray();
        float sum = weights.Sum();
        float[] Pass(float[] from, int dx, int dy)
        {
            var to = new float[from.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    for (int i = -reach; i <= reach; i++)
                        if (x + i * dx >= 0 && x + i * dx < width && y + i * dy >= 0 && y + i * dy < height)
                            to[y * width + x] += from[(y + i * dy) * width + x + i * dx] * weights[i + reach] / sum;
            return to;
        }
        return Pass(Pass(ink, 1, 0), 0, 1);
    }

    private static HashSet<int> BakedIds(UiPage page)
        => page.DisplayList.Batches.Where(static b => b.Texture.Kind == TextureKind.Baked).Select(static b => b.Texture.Id).ToHashSet();

    private static List<BakedTexture> Kept(UiPage page, int upTo = 2000)
        => Enumerable.Range(1, upTo).Select(page.Baked.Get).Where(static t => t != null).ToList();

    /// <summary>The shadow is the gaussian of the text, for small and large blurs, at every device scale, under transforms.</summary>
    [TestCase(2f, 1f, "")]
    [TestCase(7f, 1f, "")]
    [TestCase(24f, 1f, "")]
    [TestCase(40f, 1f, "")]
    [TestCase(6f, 2f, "")]
    [TestCase(24f, 2f, "")]
    [TestCase(8f, 1f, "transform: rotate(20deg)")]
    [TestCase(8f, 1f, "transform: scale(1.5)")]
    public void ABlurredShadowIsTheGaussianOfTheText(float blur, float scale, string transform)
    {
        float sigma = blur / 2f * scale * (transform.Contains("scale", System.StringComparison.Ordinal) ? 1.5f : 1f);
        var expected = Gaussian(Ink(Open("text-shadow: 0 0 0 #000;" + transform, scale: scale), scale), (int)(Width * scale), sigma);
        var actual = Ink(Open($"text-shadow: 0 0 {blur}px #000;" + transform, scale: scale), scale);
        float peak = expected.Max();
        Assert.Greater(peak, 0.1f, "there is something to compare");
        float worst = expected.Zip(actual, static (a, b) => Math.Abs(a - b)).Max();
        Assert.Less(worst, 0.06f * peak + 0.008f);
        Assert.AreEqual(expected.Sum(), actual.Sum(), 0.03f * expected.Sum(), "as much ink");
    }

    /// <summary>The first shadow is on top, sharp and blurred ones mixed.</summary>
    [Test] public void SeveralShadowsKeepTheirOrder()
    {
        var page = Open("text-shadow: 0 0 4px #f00, 0 0 0 #0f0, 0 0 20px #00f");
        var colors = new List<(float, float, float)>();
        for (int i = 0; i < page.DisplayList.VertexCount; i++)
        {
            var v = page.DisplayList.Vertices[i];
            if (colors.Count == 0 || colors[^1] != (v.R, v.G, v.B)) colors.Add((v.R, v.G, v.B));
        }
        Assert.AreEqual(new[] { (0f, 0f, 1f), (0f, 1f, 0f), (1f, 0f, 0f) }, colors);
        Assert.AreEqual(2, BakedIds(page).Count, "each blur has its own mask");
    }

    /// <summary>Moving, fading and recolouring keep the mask, and the picture still changes.</summary>
    [TestCase("left", "80px")]
    [TestCase("opacity", "0.5")]
    [TestCase("text-shadow", "0 0 12px #080")]
    [TestCase("text-shadow", "5px 9px 12px #000")]
    public void AChangeThatKeepsTheShapeBakesNothing(string property, string value)
    {
        var page = Open("text-shadow: 0 0 12px #000");
        var (ids, before) = (BakedIds(page), Ink(page));
        page.Document.GetElementById("t").SetStyle(property, value);
        Assert.IsTrue(page.Update(0.1));
        Assert.AreEqual(ids, BakedIds(page));
        Assert.AreEqual(1, Kept(page).Count);
        Assert.AreNotEqual(before, Ink(page));
    }

    /// <summary>The second frame shows the new shape, also when the texts have the same length and width.</summary>
    [TestCase("bd", "db", "text-shadow: 0 0 6px #000")]
    [TestCase("Glow", "Glow", "text-shadow: 0 0 7px #000")]
    [TestCase("Glow", "Glow", "text-shadow: 0 0 6px #000; letter-spacing: 1px")]
    [TestCase("Glow", "Glow", "text-shadow: 0 0 6px #000; font-size: 41px")]
    public void AnotherTextBlurOrSizeShowsInTheNextFrame(string first, string second, string style)
    {
        var page = Open("text-shadow: 0 0 6px #000", first);
        var before = Ink(page);
        var element = page.Document.GetElementById("t");
        element.TextContent = second;
        foreach (string declaration in style.Split("; ")) element.SetStyle(declaration.Split(": ")[0], declaration.Split(": ")[1]);
        page.Update(0.1);
        var after = Ink(page);
        Assert.AreNotEqual(before, after);
        Assert.AreEqual(Ink(Open(style, second)), after, "the same picture as a page that starts like this");
    }

    /// <summary>The same text in another place, and laid out again, uses the same mask.</summary>
    [Test] public void EqualTextsShareOneMask()
    {
        var page = Open("text-shadow: 0 0 20px #000", "Glow<br>Glow");
        Assert.AreEqual(1, Kept(page).Count);
        page.Document.GetElementById("t").SetStyle("padding", "4px");
        page.Update(0.1);
        Assert.AreEqual(1, Kept(page).Count);
        Assert.IsFalse(page.Update(0.2), "nothing changed");
    }

    /// <summary>An animated blur makes a mask per frame; the old ones are dropped.</summary>
    [Test] public void AnAnimatedBlurKeepsMemoryBounded()
    {
        var page = Open("animation: glow 5s linear");
        var first = Ink(page);
        for (int frame = 1; frame <= 200; frame++) Assert.IsTrue(page.Update(frame / 60.0), "frame " + frame);
        Assert.AreNotEqual(first, Ink(page));
        Assert.LessOrEqual(Kept(page).Count, 66);
        Assert.Less(Kept(page).Sum(static t => t.Rgba.Count), 8 * 1024 * 1024);
    }

    /// <summary>A wide glow is baked small, and huge letters stop at the largest mask.</summary>
    [TestCase("font-size: 40px; text-shadow: 0 0 200px #000", 64 * 1024)]
    [TestCase("font-size: 3000px; text-shadow: 0 0 2px #000", 5 * 1024 * 1024)]
    [TestCase("font-size: 40px; text-shadow: 0 0 1000000px #000", 64 * 1024)]
    public void AMaskIsNeverLarge(string style, int bytes)
    {
        var mask = Kept(Open(style)).Single();
        Assert.Less(mask.Rgba.Count, bytes);
    }

    [Test] public void SpacesAndHiddenShadowsBakeNothingToDraw()
    {
        Assert.AreEqual(0, BakedIds(Open("text-shadow: 0 0 9px #000; white-space: pre", "&nbsp;")).Count);
        Assert.AreEqual(0, Kept(Open("text-shadow: 0 0 9px transparent")).Count);
    }
}
