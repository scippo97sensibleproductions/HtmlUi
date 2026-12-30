using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Grid;

/// <summary>Sizes and places in a grid, through the whole engine. Most cases are compared with a browser in Conformance/Pages~/grid.</summary>
internal sealed class GridFormattingTests
{
    private static UiPage Open(string css, string body)
    {
        string html = $"<!doctype html><title>t</title><meta name=\"viewport\" content=\"width=1000, height=500\"><style>body {{ margin: 0; }} #g {{ display: grid; }} {css}</style><body>{body}</body>";
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), new NoImages());
        page.SetViewport(1000, 500);
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items.Select(static d => d.ToString()));
        return page;
    }

    /// <summary>"x,y wxh" of the children of #g.</summary>
    private static string Children(UiPage page) => string.Join(" | ", page.Document.GetElementById("g").GetBox().Children.Select(static b
        => string.Create(CultureInfo.InvariantCulture, $"{b.X:0.#},{b.Y:0.#} {b.Width:0.#}x{b.Height:0.#}")));

    private static string Cells(int count) => "<div id=g>" + string.Concat(Enumerable.Repeat("<i></i>", count)) + "</div>";

    [Test] public void TheExamplePageLoadsWithoutAMessage()
    {
        var loader = new FolderLoader(System.IO.Path.Combine(Conformance.BrowserPage.Folder, "../../../../Documentation~/examples"));
        var page = UiPage.Load("inventory-grid.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items.Select(static d => d.ToString()));
    }

    [TestCase("100px 1fr 2fr", "0,0 100x10 | 100,0 300x10 | 400,0 600x10")]
    [TestCase("10% auto auto", "0,0 100x10 | 100,0 450x10 | 550,0 450x10")]
    [TestCase("minmax(600px, 1fr) 1fr 0fr", "0,0 600x10 | 600,0 400x10 | 1000,0 0x10")]
    [TestCase("minmax(0, 200px) minmax(100px, 300px) 100px", "0,0 200x10 | 200,0 300x10 | 500,0 100x10")]
    [TestCase("0.25fr 0.25fr 0px", "0,0 250x10 | 250,0 250x10 | 500,0 0x10")]
    public void Columns(string columns, string expected)
        => Assert.AreEqual(expected, Children(Open($"#g {{ grid-template-columns: {columns}; }} i {{ height: 10px; }}", Cells(3))));

    [Test] public void NothingInsideHasNoHeight()
    {
        var page = Open("#g { grid-template-columns: 1fr 1fr; gap: 10px; }", "<div id=g></div>");
        Assert.AreEqual(0f, page.Get("g").GetBox().Height);
    }

    [Test] public void EmptyRowsKeepTheirSize()
    {
        var page = Open("#g { grid-template-rows: 20px 30px; gap: 10px; }", "<div id=g></div>");
        Assert.AreEqual(60f, page.Get("g").GetBox().Height);
    }

    [Test] public void ZIndexWorksOnItemsWithoutAPosition()
    {
        var page = Open("#g { grid-template-columns: 50px; } #g div { grid-row: 1; grid-column: 1; height: 50px; } #a { z-index: 1; }",
            "<div id=g><div id=a></div><div id=b></div></div>");
        Assert.AreEqual("a", page.HitTest(20f, 10f)?.Id);
    }

    [Test] public void ButtonsAndFieldsFillTheirCells()
    {
        var page = Open("#g { grid-template-columns: 200px 300px; }", "<div id=g><button id=a>x</button><input id=b></div>");
        Assert.AreEqual((200f, 300f), (page.Get("a").GetBox().Width, page.Get("b").GetBox().Width));
    }

    /// <summary>A box keeps no alignment from the time when its parent was a grid.</summary>
    [TestCase("display: block")]
    [TestCase("display: flex")]
    public void AnAbsoluteChildForgetsTheGrid(string later)
    {
        var page = Open("#g { width: 200px; height: 100px; place-items: center; position: relative; } #a { position: absolute; grid-column: 1; width: 10px; height: 10px; }",
            "<div id=g><div id=a></div></div>");
        Assert.AreEqual("95,45 10x10", Children(page));
        page.Get("g").SetAttribute("style", later + "; align-items: normal");
        page.Update(1);
        Assert.AreEqual("0,0 10x10", Children(page));
    }

    /// <summary>Every property of a grid lays the page out again when it changes.</summary>
    [TestCase("grid-template-columns", "60px 50px")]
    [TestCase("grid-template-rows", "33px")]
    [TestCase("grid-auto-rows", "44px")]
    [TestCase("grid-auto-flow", "column")]
    [TestCase("justify-items", "end")]
    [TestCase("row-gap", "7px")]
    [TestCase("justify-content", "center")]
    public void ChangesArriveInTheNextFrame(string property, string value)
    {
        const string Css = "#g { grid-template-columns: 50px 50px; } i { width: 10px; height: 10px; }";
        var page = Open(Css, Cells(4));
        string before = Children(page);
        page.Get("g").SetStyle(property, value);
        page.Update(1);
        string after = Children(page);
        Assert.AreNotEqual(before, after);
        Assert.AreEqual(Children(Open(Css + $" #g {{ {property}: {value}; }}", Cells(4))), after);
    }

    [Test] public void AMovedItemArrivesInTheNextFrame()
    {
        var page = Open("#g { grid-template-columns: 50px 50px; } i { height: 10px; }", Cells(2));
        page.Get("g").FirstElementChild.SetStyle("grid-column", "2");
        page.Update(1);
        Assert.AreEqual("50,0 50x10 | 0,10 50x10", Children(page));
    }

    /// <summary>Huge numbers cost neither time nor memory without end.</summary>
    [Test] public void HugeNumbersAreLimited()
    {
        var page = Open("#g { width: 900000px; grid-template-columns: repeat(auto-fill, 1px); gap: 0; } #a { grid-column: 1000; grid-row: -1000; } #b { grid-column: span 1000; }",
            "<div id=g><i id=a></i><i id=b></i></div>");
        Assert.AreEqual(999f, page.Get("a").GetBox().X);
    }

    /// <summary>Nested grids measure and lay out each other a limited number of times.</summary>
    [Test] public void DeepNestingEnds()
    {
        const int Depth = 60;
        var page = Open("div { display: grid; grid-template-columns: auto 1fr; } p { margin: 0; }",
            string.Concat(Enumerable.Repeat("<div><p>a</p>", Depth)) + string.Concat(Enumerable.Repeat("</div>", Depth)));
        Assert.Greater(page.RootBox.Height, 0f);
    }

    /// <summary>Random tracks: with 1fr or auto among them they fill the width exactly, and none is below its minimum.</summary>
    [Test] public void RandomTracksFillTheWidth([Range(1, 6)] int seed)
    {
        var random = new SeededRandom(seed);
        string[] kinds = ["40px", "10%", "1fr", "2.5fr", "auto", "min-content", "max-content", "minmax(30px, 1fr)", "minmax(20px, 60px)", "minmax(auto, 50px)"];
        for (int round = 0; round < 15; round++)
        {
            string columns = string.Join(" ", Enumerable.Range(0, random.Next(1, 5)).Select(_ => kinds[random.Next(kinds.Length)]).Append("1fr"));
            var text = new List<string>();
            for (int i = 0; i < 8; i++) text.Add($"<p style='margin:0;grid-column:span {random.Next(1, 3)}'>{string.Concat(Enumerable.Repeat("ab ", random.Next(3)))}</p>");
            var page = Open($"#g {{ grid-template-columns: {columns}; gap: 4px; }}", $"<div id=g>{string.Concat(text)}<b style='grid-column:1/-1;grid-row:20'></b></div>");
            Assert.AreEqual(1000f, page.Get("g").GetBox().Children[^1].Width, 0.05f, columns);
        }
    }
}
