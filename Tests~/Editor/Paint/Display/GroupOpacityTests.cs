using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>
/// Boxes that fade as one picture. The expected picture needs no second renderer: a faded group is a mix of the page with
/// the group and the page without it, so opacities of 0 and 1, which are drawn without any group, give every other one.
/// </summary>
[TestFixture]
internal sealed class GroupOpacityTests
{
    private const int Width = 160, Height = 120;

    /// <summary>Groups keep their place in the paint order at opacity 1 too, because of the z-index.</summary>
    private const string Css = "body { margin: 0; background: #246; color: #fff; font-size: 20px } div { position: absolute; box-sizing: border-box } .g { z-index: 0 }"
        + " .a { left: 10px; top: 10px; width: 80px; height: 60px; background: #e62 } .b { left: 40px; top: 30px; width: 80px; height: 60px; background: #2c8 }";

    private static UiPage Open(string body, float scale = 1f)
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width={Width},height={Height}'><style>{Css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport((int)(Width * scale), (int)(Height * scale));
        page.Update(0);
        return page;
    }

    private static byte[] Render(UiPage page, float scale = 1f)
    {
        var image = new RasterImage((int)(Width * scale), (int)(Height * scale));
        SoftwareRasterizer.Render(page.DisplayList, new DisplayTestHelpers.TestTextures(new PaintContext { Atlas = page.Atlas, Baked = page.Baked }), image, Color4.Black);
        return (byte[])image.Rgba;
    }

    /// <summary>Replaces every "@0.4" in the body by an opacity; which ones are shown in full is given by the bits.</summary>
    private static (string Body, float Weight) Corner(string body, int bits)
    {
        var parts = body.Split('@');
        var result = new StringBuilder(parts[0]);
        float weight = 1f;
        for (int i = 1; i < parts.Length; i++)
        {
            float opacity = float.Parse(parts[i][..3], System.Globalization.CultureInfo.InvariantCulture);
            bool isShown = (bits >> (i - 1) & 1) != 0;
            weight *= isShown ? opacity : 1f - opacity;
            result.Append("opacity:").Append(isShown ? '1' : '0').Append(parts[i][3..]);
        }
        return (result.ToString(), weight);
    }

    private static UiPage OpenFaded(string body, float scale = 1f) => Open(body.Replace("@", "opacity:", StringComparison.Ordinal), scale);

    /// <summary>The largest difference of a channel to the mix of all pages with the groups shown or hidden.</summary>
    private static float WorstDifference(string body, float scale = 1f)
    {
        var actual = Render(OpenFaded(body, scale), scale);
        var expected = new float[actual.Length];
        for (int bits = 0; bits < 1 << body.Count(static c => c == '@'); bits++)
        {
            var (corner, weight) = Corner(body, bits);
            var picture = Render(Open(corner, scale), scale);
            for (int i = 0; i < picture.Length; i++) expected[i] += picture[i] * weight;
        }
        return actual.Zip(expected, static (a, b) => Math.Abs(a - b)).Max();
    }

    [TestCase("<div class=g style='@0.5'><div class=a></div><div class=b></div></div>", TestName = "OverlappingChildren")]
    [TestCase("<div class='a g' style='@0.4'>Text</div>", TestName = "TextOnItsBackground")]
    [TestCase("<div class='a g' style='@0.4;border:6px solid #000;border-radius:20px;box-shadow:4px 4px 10px #000'>Tx</div>", TestName = "ShadowBorderAndBackground")]
    [TestCase("<div class=g style='@0.7'><div class=a></div><div class='b g' style='@0.5'><div class=a></div></div></div>", TestName = "NestedGroups")]
    [TestCase("<div class='a g' style='@0.7'><div class='b g' style='@0.5'><div class='a g' style='@0.6'>Deep<div class=b></div></div></div></div>", TestName = "ThreeLevels")]
    [TestCase("<div class='a g' style='@0.5'>One</div><div class='b g' style='@0.6'>Two</div>", TestName = "SiblingsOnEachOther")]
    [TestCase("<div class='a g' style='@0.5'>One</div><div class='b g' style='@0.6;left:95px'>Two</div>", TestName = "SiblingsBesideEachOther")]
    [TestCase("<div style='overflow:hidden;width:70px;height:50px;border-radius:20px'><div class='a g' style='@0.5'><div class=b></div></div></div>", TestName = "ClippedFromOutside")]
    [TestCase("<div class='a g' style='@0.5;overflow:hidden;border-radius:20px'><div class=b>Clip</div></div>", TestName = "ClippingItself")]
    [TestCase("<div class='a g' style='@0.5;clip-path:polygon(0 0, 100% 0, 50% 100%)'><div class=b>Clip</div></div>", TestName = "ClipPath")]
    [TestCase("<div class='a g' style='@0.5;transform:rotate(25deg) scale(1.2)'>Turn<div class=b></div></div>", TestName = "Transformed")]
    [TestCase("<div class='a g' style='@0.5'><div class='b g' style='@0.5;transform:rotate(-20deg)'>In<div class=a></div></div></div>", TestName = "TransformedInside")]
    [TestCase("<div class='a g' style='@0.5;left:-30px;top:-20px'>Edge<div class=b></div></div><div class='a g' style='@0.6;left:-20px;top:-10px'>Edge<div class=b></div></div>", TestName = "HangingOverTheEdge")]
    [TestCase("<div class='a g' style='@0.5'>One</div><div class='a g' style='@0.6;left:15px'>Two</div><div class='a g' style='@0.7;left:20px;top:15px'>Three</div>", TestName = "ThreeSiblingsOnEachOther")]
    [TestCase("<div class='a g' style='@0.5;text-shadow:0 0 8px #000;background:none'>Glow</div>", TestName = "TextOnItsGlow")]
    [TestCase("<div class='a g' style='@0.5;background:none;text-decoration:underline'>gjpqy</div>", TestName = "UnderlineUnderText")]
    [TestCase("<div class='a g' style='@0.5;background:none;letter-spacing:-6px'>MMMM</div>", TestName = "LettersOnEachOther")]
    [TestCase("<div class='a g' style='@0.5;border:4px solid #fff;background:none'><div style='left:2px;top:2px;width:30px;height:20px;background:#000'></div></div>", TestName = "BoxInsideABorder")]
    [TestCase("<div class='a g' style='@0.5;border:4px solid #fff;background:none'><div style='left:-3px;top:2px;width:30px;height:20px;background:#000'></div></div>", TestName = "BoxOnABorder")]
    [TestCase("<div class='a g' style='@0.5;border:4px solid;border-color:#f00 #0f0 #00f #ff0;background:none'></div>", TestName = "BorderWithFourColours")]
    [TestCase("<div class=g style='@0.5;width:90px;height:40px;overflow:auto'><div class=a style='height:90px'>Scroll</div></div>", TestName = "ScrolledContentUnderItsBar")]
    public void AGroupFadesAsOnePicture(string body)
    {
        Assert.LessOrEqual(WorstDifference(body), 2f);
        Assert.LessOrEqual(WorstDifference(body, 1.5f), 2f, "at another device scale");
    }

    /// <summary>Random pages with up to four groups inside and beside each other.</summary>
    [Test] public void RandomPagesFadeAsOnePicture([Range(1, 60)] int seed)
    {
        var random = new SeededRandom(seed);
        int groups = 0;
        string body = string.Concat(Enumerable.Range(0, 4).Select(_ => Box(0)));
        Assert.LessOrEqual(WorstDifference(body), 3f, body);

        string Box(int depth)
        {
            var style = new StringBuilder();
            style.Append(CultureInfo.InvariantCulture, $"left:{random.Next(-20, 110)}px;top:{random.Next(-20, 80)}px;width:{random.Next(10, 90)}px;height:{random.Next(10, 70)}px;");
            string color = $"rgba({random.Next(256)},{random.Next(256)},{random.Next(256)},{random.Next(1, 5) / 4f})";
            bool isGroup = groups < 4 && random.Next(2) == 0;
            if (isGroup) { groups++; style.Append(CultureInfo.InvariantCulture, $"@0.{random.Next(1, 10)};"); }
            if (random.Next(4) > 0) style.Append(CultureInfo.InvariantCulture, $"background:{color};");
            if (random.Next(4) == 0) style.Append(CultureInfo.InvariantCulture, $"border:{random.Next(1, 8)}px solid {color};");
            if (random.Next(4) == 0) style.Append(CultureInfo.InvariantCulture, $"border-radius:{random.Next(1, 30)}px;");
            if (random.Next(5) == 0) style.Append(CultureInfo.InvariantCulture, $"box-shadow:3px 2px {random.Next(0, 9)}px #000;");
            if (random.Next(5) == 0) style.Append("overflow:hidden;");
            if (random.Next(6) == 0) style.Append(CultureInfo.InvariantCulture, $"transform:rotate({random.Next(-90, 90)}deg);");
            if (random.Next(8) == 0) style.Append("clip-path:polygon(0 0, 100% 20%, 60% 100%);");
            string inside = random.Next(3) == 0 ? "Ab" : "";
            for (int i = random.Next(3); i > 0 && depth < 3; i--) inside += Box(depth + 1);
            return $"<div{(isGroup ? " class=g" : "")} style='{style}'>{inside}</div>";
        }
    }

    /// <summary>Without overlapping shapes a fade needs neither a layer nor another draw call.</summary>
    [TestCase("<div class='a g' style='@0.5'></div>")]
    [TestCase("<div class='a g' style='@0.5;background:none'>Only text VAVA To.</div>")]
    [TestCase("<div class='a g' style='@0.5;background:none;border:3px solid #fff;padding:5px'>Text</div>")]
    [TestCase("<div class=g style='@0.5'><div class=a></div><div class=b style='left:90px'></div><div class='b g' style='@0.5;top:75px;left:0'></div></div>")]
    public void SeparateShapesFadeWithoutALayer(string body)
    {
        var (faded, full) = (OpenFaded(body).DisplayList, Open(Corner(body, -1).Body).DisplayList);
        Assert.AreEqual(0, faded.LayerCount);
        Assert.AreEqual((full.Batches.Count, full.VertexCount), (faded.Batches.Count, faded.VertexCount));
    }

    /// <summary>Many faded buttons share one layer, and cards on each other move to free places in it.</summary>
    [Test] public void ManyGroupsShareOneLayer()
    {
        string Card(int left, int top) => $"<div class='a g' style='@0.5;width:30px;height:25px;left:{left}px;top:{top}px'>A</div>";
        string beside = string.Concat(Enumerable.Range(0, 12).Select(i => Card(i % 4 * 40, i / 4 * 40)));
        string stacked = string.Concat(Enumerable.Range(0, 9).Select(i => Card(20 + i * 4, 20 + i * 3)));
        Assert.AreEqual(1, OpenFaded(beside).DisplayList.LayerCount);
        Assert.AreEqual(1, OpenFaded(stacked).DisplayList.LayerCount);
        Assert.LessOrEqual(WorstDifference(stacked), 3f);
    }

    /// <summary>Layers are as large as the page, so there are never more than four; what is left fades like before.</summary>
    [Test] public void TheNumberOfLayersIsLimited()
    {
        string page = string.Concat(Enumerable.Repeat("<div class='a g' style='@0.5;left:0;top:0;width:160px;height:120px'>Full</div>", 9));
        var list = OpenFaded(page).DisplayList;
        Assert.AreEqual(4, list.LayerCount);
        Assert.IsTrue(list.Batches.All(b => b.Layer <= list.LayerCount && (b.Texture.Kind != TextureKind.Layer || b.Layer == 0 || b.Texture.Id < b.Layer)));
    }

    /// <summary>What nobody sees costs nothing.</summary>
    [TestCase("left:500px")]
    [TestCase("opacity:0")]
    public void AnInvisibleGroupHasNoLayer(string style)
        => Assert.AreEqual(0, OpenFaded($"<div class='a g' style='@0.5;{style}'>Text</div>").DisplayList.LayerCount);

    /// <summary>Every frame shows its own opacity, and the ends of a fade meet the picture without a group.</summary>
    [Test] public void TheNextFrameShowsTheNextOpacity()
    {
        const string Body = "<div id=t class='a g' style='opacity:{0}'>Text<div class=b></div></div>";
        var page = Open(string.Format(CultureInfo.InvariantCulture, Body, "1"));
        var full = Render(page);
        double time = 0;
        foreach (string opacity in new[] { "0.999", "0.5", "0.4", "0.001", "0", "0.4", "1" })
        {
            page.Document.GetElementById("t").SetStyle("opacity", opacity);
            Assert.IsTrue(page.Update(time += 0.1));
            Assert.IsFalse(page.Update(time += 0.1), "nothing changed");
            Assert.AreEqual(Render(Open(string.Format(CultureInfo.InvariantCulture, Body, opacity))), Render(page), opacity);
            if (opacity is "0.999") Assert.LessOrEqual(Render(page).Zip(full, static (a, b) => Math.Abs(a - b)).Max(), 1);
        }
        Assert.AreEqual(full, Render(page));
    }

    /// <summary>A change inside a group that keeps all counts shows too.</summary>
    [Test] public void AChangeInsideALayerShowsInTheNextFrame()
    {
        const string Body = "<div class='a g' style='opacity:.5'>Text<div class=b id=t style='{0}'></div></div>";
        var page = Open(string.Format(CultureInfo.InvariantCulture, Body, ""));
        var before = Render(page);
        page.Document.GetElementById("t").SetStyle("left", "45px");
        page.Update(0.1);
        Assert.AreNotEqual(before, Render(page));
        Assert.AreEqual(Render(Open(string.Format(CultureInfo.InvariantCulture, Body, "left:45px"))), Render(page));
    }

    /// <summary>A fade runs every frame, so building it again takes no new memory.</summary>
    [Test] public void AFadingPageIsBuiltWithoutNewMemory()
    {
        var root = DisplayTestHelpers.Box(0, 0, 200, 120, s => (s.BackgroundColor, s.Opacity) = (Color4.White, 0.5f));
        for (int i = 0; i < 20; i++)
        {
            var card = DisplayTestHelpers.Box(i * 9, i * 5, 40, 30, s => (s.BackgroundColor, s.Opacity) = (Color4.Black, 0.5f), root);
            DisplayTestHelpers.Box(2, 2, 10, 10, s => s.BackgroundColor = Color4.White, card);
        }
        var context = DisplayTestHelpers.Context();
        (context.ViewportWidth, context.ViewportHeight) = (200f, 120f);
        var (order, list, builder) = (PaintOrder.Of(root), new DisplayList(), new DisplayListBuilder());
        for (int i = 0; i < 3; i++) builder.Build(order, context, list);
        Assert.Greater(list.LayerCount, 1);
        long allocated = long.MaxValue;
        // The runtime itself allocates now and then while it optimises, so the best of a few builds counts.
        for (int i = 0; i < 5; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            builder.Build(order, context, list);
            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.AreEqual(0, allocated);
    }
}
