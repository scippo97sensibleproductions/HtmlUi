#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Tests.Engine;
using HtmlUi.Text;
using HtmlUi.Unity;
using NUnit.Framework;
using UnityEngine;

namespace HtmlUi.Tests.Unity;

/// <summary>The shader has to draw the same picture as the C# renderer, which all other picture tests use.</summary>
public sealed class GpuMatchesRasterTests
{
    private const int Size = 256;
    private const string Head = "<!doctype html><title>t</title><meta name=\"viewport\" content=\"width=256, height=256\"><style>body { margin: 0; background: #203040; } div, img { position: absolute; left: 40px; top: 40px; width: 160px; height: 120px; }</style>";

    /// <summary>Same picture, also after a change that keeps the number of vertices.</summary>
    [TestCase("<div style=\"background: #e06020\"></div>")]
    [TestCase("<div style=\"background: rgba(200, 100, 50, .5); border-radius: 40px 0 20px 5px\"></div>")]
    [TestCase("<div style=\"border: 6px solid #fc0; border-left-width: 20px; border-radius: 30px\"></div>")]
    [TestCase("<div style=\"background: linear-gradient(30deg, #f00, #00f)\"></div>")]
    [TestCase("<div style=\"background: linear-gradient(45deg, #fff 50%, #000 50%) 0 0 / 16px 16px\"></div>")]
    [TestCase("<div style=\"box-shadow: 8px 10px 12px 4px #000; border-radius: 20px\"></div>")]
    [TestCase("<div style=\"box-shadow: inset 8px 10px 12px 6px #f0f; border-radius: 20px; background: #888\"></div>")]
    [TestCase("<div style=\"transform: rotate(20deg) skew(10deg); background: #0c8\"></div>")]
    [TestCase("<div style=\"overflow: hidden; border-radius: 30px\"><div style=\"background: #0c8\"></div></div>")]
    [TestCase("<div style=\"font-size: 40px; color: #fff\">Text gj</div>")]
    [TestCase("<div style=\"font-size: 40px; color: #fff; text-shadow: 0 0 20px #4cf, 3px 4px 2px #f00\">Glow gj</div>")]
    [TestCase("<div style=\"opacity: .5; background: #e06020; font-size: 40px; color: #fff; border: 6px solid #fff\">Fade</div>")]
    [TestCase("<div style=\"opacity: .7; background: #e06020\">A<div style=\"opacity: .5; background: #0c8; border-radius: 20px\">B<div style=\"background: #00f; width: 30px\"></div></div></div>")]
    [TestCase("<div style=\"opacity: .5; background: #e06020; width: 60px; height: 50px\">One</div><div style=\"opacity: .6; background: #0c8; width: 70px; height: 40px; top: 60px\">Two</div>")]
    [TestCase("<img src=\"runtime:picture\" style=\"image-rendering: pixelated\">")]
    [TestCase("<div style=\"background: #e06020 url(missing.png)\"></div>")]
    [TestCase("<div style=\"border: 20px solid #000; border-image: url(runtime:picture) 1 fill round\"></div>")]
    [TestCase("<div style=\"border: 20px solid #000; border-image: url(runtime:picture) 1 repeat; image-rendering: pixelated; rotate: 10deg\"></div>")]
    public void SamePicture(string body)
    {
        var picture = new Texture2D(4, 4, TextureFormat.RGBA32, false, true);
        var runtime = new RuntimeTextures();
        var loader = new MemoryLoader().Add("t.html", Head + body);
        HtmlUiRenderer renderer = null;
        Material material = null;
        using var textures = new HtmlUiTextures(loader, static _ => { }, runtime);
        try
        {
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)(i * 16), (byte)(255 - i * 16), (byte)(i % 4 * 80), 255);
            picture.SetPixels32(pixels);
            picture.Apply();
            runtime.Register("picture", picture, everyFrame: false);

            var page = UiPage.Load("t.html", loader, textures);
            page.SetViewport(Size, Size);
            page.Update(0);

            material = new Material(Resources.Load<Shader>("HtmlUi/HtmlUi"));
            renderer = new HtmlUiRenderer(material);
            renderer.EnsureTarget(Size, Size);
            AssertSame("first picture");
            foreach (var element in page.Document.Elements)
                if (element.TagName is "div" or "img") element.SetStyle("left", "60px");
            Assert.IsTrue(page.Update(0.1));
            AssertSame("after a move");

            void AssertSame(string when)
            {
                renderer.Render(page, textures);
                var expected = new RasterImage(Size, Size);
                SoftwareRasterizer.Render(page.DisplayList, new SoftwareTextures(page, pixels), expected, Color4.Black);
                Assert.Less(Difference(ReadBack(renderer.Target), expected), 1.0, when + ": mean difference of a channel, of 255");
            }
        }
        finally
        {
            renderer?.Dispose();
            UnityObjects.Release(material);
            UnityObjects.Release(picture);
        }
    }

    /// <summary>Rows start at the bottom, see Texture2D.GetPixels32.html.</summary>
    private static Color32[] ReadBack(RenderTexture target)
    {
        var copy = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
        var before = RenderTexture.active;
        try
        {
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = before;
            UnityObjects.Release(copy);
        }
    }

    /// <summary>Difference.</summary>
    private static double Difference(IReadOnlyList<Color32> actual, RasterImage expected)
    {
        double sum = 0;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var a = actual[(Size - 1 - y) * Size + x];
                var b = expected.GetPixel(x, y);
                sum += Math.Abs(a.r - b.R) + Math.Abs(a.g - b.G) + Math.Abs(a.b - b.B);
            }
        return sum / (Size * Size * 3);
    }

    /// <summary>The same sources for the C# renderer, whose rows start at the top.</summary>
    private sealed class SoftwareTextures(UiPage page, Color32[] picture) : IRasterTextures
    {
        /// <summary>Try get.</summary>
        public bool TryGet(in TextureRef reference, out RasterTexture texture)
        {
            texture = default;
            if (reference.Kind == TextureKind.GlyphPage) texture = RasterTexture.Coverage(page.Atlas.Pages[reference.Id].Pixels, GlyphAtlas.PageSize, GlyphAtlas.PageSize);
            if (reference.Kind == TextureKind.Baked && page.Baked.Get(reference.Id) is { } baked)
                texture = RasterTexture.Rgba(baked.Rgba, baked.Width, baked.Height, reference.Repeat);
            if (reference.Kind == TextureKind.Image && reference.Address == "runtime:picture")
            {
                var rows = new byte[64];
                for (int i = 0; i < 16; i++)
                {
                    var from = picture[(3 - i / 4) * 4 + i % 4];
                    (rows[i * 4], rows[i * 4 + 1], rows[i * 4 + 2], rows[i * 4 + 3]) = (from.r, from.g, from.b, from.a);
                }
                texture = RasterTexture.Rgba(rows, 4, 4, reference.Repeat, reference.Pixelated);
            }
            return texture.IsValid;
        }
    }
}
#endif
