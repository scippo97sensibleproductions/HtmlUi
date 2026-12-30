using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Boxes of unchanged elements are used again. Whatever changed, the result has to be that of a new layout of the whole page.</summary>
internal sealed class LayoutReuseTests
{
    private const string Page = """
        <!doctype html><title>t</title><style>
        body { margin: 0; font-size: 16px; } .row { display: flex; gap: 5%; padding: 2%; } .wrap { flex-wrap: wrap; } .column { flex-direction: column; align-items: center; }
        .grow { flex: 1; } .rel { position: relative; left: 7px; top: 3%; } .abs { position: absolute; right: 5px; bottom: 10%; } .fix { position: fixed; left: 50%; }
        .pad { padding: 3%; margin: 10px auto; } .half { width: 50%; } .scroll { overflow: auto; height: 60px; } .big { font-size: 30px; } .gone { display: none; }
        .inline { display: inline; } .block { display: block; } .turn { transform: rotate(5deg); } .cut { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        .before::before { content: "-> "; } .slow { transition: width 1s, padding 1s; } .ratio { aspect-ratio: 2; width: 40px; } .order { order: -1; }
        </style><body>
        <div class="row" id="a"><p class="grow">One two three four</p><span>five <b class="rel">six</b> seven</span><button>Press me</button><input value="text"></div>
        <div class="row column" id="b"><div class="pad half">eight <i>nine <u>ten</u></i><div class="abs">out</div></div><img width="30" height="20"><div class="scroll"><p>a</p><p>b</p><p>c</p><p>d</p></div></div>
        <div id="c">text <span class="inline">in <em class="before">line</em></span> more text that is long enough to need a second line <div class="rel"><p>block <span class="abs">x</span></p></div> after</div>
        <ul id="d" class="wrap row"><li>1</li><li class="cut half">22 222 2222 22222 222222</li><li class="turn">333<div class="fix">fixed</div></li></ul>
        </body>
        """;

    private static readonly string[] Classes =
        ["row", "wrap", "column", "grow", "rel", "abs", "fix", "pad", "half", "scroll", "big", "gone", "inline", "block", "turn", "cut", "before", "slow", "ratio", "order"];

    private const string GridPage = """
        <!doctype html><title>t</title><style>
        body { margin: 0; font-size: 16px; } .grid { display: grid; grid-template-columns: 1fr 2fr auto; gap: 5% 4px; padding: 2%; } .inline { display: inline-grid; } .row { display: flex; }
        .fill { grid-template-columns: repeat(auto-fill, minmax(70px, 1fr)); } .fit { grid-template-columns: repeat(auto-fit, 60px); justify-content: center; } .rows { grid-template-rows: 1fr 30% auto; }
        .auto { grid-auto-rows: 20px 35px; } .flow { grid-auto-flow: column dense; } .middle { place-items: center; } .base { align-items: baseline; } .wide { grid-column: span 2; } .tall { grid-row: span 2; }
        .second { grid-column: 2; } .last { grid-column: 1 / -1; } .end { place-self: end; margin: auto; } .abs { position: absolute; } .rel { position: relative; } .high { height: 200px; } .limit { max-height: 90px; }
        .square { aspect-ratio: 1; } .half { width: 50%; height: 50%; } .scroll { overflow: auto; } .big { font-size: 30px; } .gone { display: none; } .order { order: -1; } .turn { transform: rotate(5deg); }
        </style><body>
        <div class="grid rel" id="a"><p class="wide">One two three four</p><span>five <b>six</b> seven</span><button>Press me</button><input value="text"><i class="abs second">out</i><div class="square">x</div></div>
        <div class="grid fill middle high" id="b"><div class="tall">eight <i>nine <u>ten</u></i></div><img width="30" height="20"><div class="grid rows"><p>a</p><p class="last">b</p><p class="end">c</p></div><em class="abs">out</em></div>
        <div id="c">text <span class="inline fit"><b>1</b><b>22</b><b>333</b></span> more text that is long enough to need a second line <div class="row"><div class="grid base"><p class="big">block</p><p>x</p></div><p class="abs">y</p></div></div>
        </body>
        """;

    private static readonly string[] GridClasses =
        ["grid", "grid", "inline", "row", "fill", "fit", "rows", "auto", "flow", "middle", "base", "wide", "tall", "second", "last", "end", "abs", "rel", "high", "limit", "square", "half", "scroll", "big", "gone", "order", "turn"];

    [Test]
    public void SameAsNewLayout([Range(1, 12)] int seed) => ChangeAndCompare(Open(), Classes, seed);

    [Test]
    public void GridsSameAsNewLayout([Range(1, 16)] int seed) => ChangeAndCompare(Open(GridPage), GridClasses, seed);

    private static void ChangeAndCompare(UiPage page, string[] classes, int seed)
    {
        var random = new SeededRandom(seed);
        double time = 0;
        page.SetViewport(500, 400);
        page.Update(time);
        var steps = new List<string>();
        for (int step = 0; step < 60; step++)
        {
            for (int i = random.Next(1, 4); i > 0; i--) steps.Add(Change(page, classes, random));
            page.Update(time += random.Next(3) * 0.2);
            string reused = Describe(page.RootBox);
            page.Document.Invalidate(DirtyKind.Layout);
            page.Update(time);
            var differences = Describe(page.RootBox).Split('\n').Zip(reused.Split('\n')).Where(static pair => pair.First != pair.Second).Take(2);
            Assert.AreEqual("", string.Join("\n", differences.Select(static pair => $"new:    {pair.First}\nreused: {pair.Second}")), string.Join("\n", steps.TakeLast(6)));
        }
    }

    /// <summary>Unchanged boxes stay.</summary>
    [Test]
    public void UnchangedBoxesStay()
    {
        var page = Open();
        page.SetViewport(500, 400);
        page.Update(0);
        var (a, b) = (page.Document.GetElementById("a").GetBox(), page.Document.GetElementById("b").GetBox());
        page.Document.GetElementById("a").FirstElementChild.TextContent = "longer than before";
        page.Update(0);
        Assert.AreNotSame(a, page.Document.GetElementById("a").GetBox());
        Assert.AreSame(b, page.Document.GetElementById("b").GetBox());
    }

    private static UiPage Open(string html = Page) => UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), new NoImages());

    /// <summary>Change.</summary>
    private static string Change(UiPage page, string[] classes, SeededRandom random)
    {
        var elements = page.Document.Body.Subtree().Skip(1).ToList();
        if (elements.Count == 0) return "";
        var element = elements[random.Next(elements.Count)];
        string at = $"<{element.TagName} class=\"{element.GetAttribute("class")}\">";
        switch (random.Next(10))
        {
            case 0 when element.FirstElementChild == null && element.TagName is not ("img" or "input"):
                element.TextContent = string.Concat(Enumerable.Repeat("word ", random.Next(6)));
                return at + " text";
            case 1:
                element.SetAttribute(element.TagName == "input" ? "value" : "width", random.Next(90).ToString(System.Globalization.CultureInfo.InvariantCulture));
                return at + " attribute";
            case 2:
                element.SetStyle("width", random.Next(3) == 0 ? null : random.Next(100) + "%");
                return at + " width";
            case 3 when elements.Count > 8:
                element.Remove();
                return at + " removed";
            case 4:
                element.ParentElement.InsertBefore(element.CloneNode(true), element);
                return at + " cloned";
            case 5:
                var target = elements[random.Next(elements.Count)];
                if (element.Subtree().Contains(target) || target.TagName is "img" or "input") return "";
                target.AppendChild(element);
                return at + $" moved into <{target.TagName} class=\"{target.GetAttribute("class")}\">";
            case 6:
                page.SetViewport(random.Next(200, 600), 400);
                return "viewport";
            default:
                string name = classes[random.Next(classes.Length)];
                element.ClassList.Toggle(name);
                return at + " toggles " + name;
        }
    }

    /// <summary>Describe.</summary>
    private static string Describe(LayoutBox root)
    {
        var text = new StringBuilder();
        void Add(LayoutBox box, int depth)
        {
            text.Append(' ', depth).Append(FormattableString.Invariant(
                $"{box.Kind} {box.Element?.TagName} at {box.X:0.##} {box.Y:0.##} size {box.Width:0.##} {box.Height:0.##} margin {box.Margin} padding {box.Padding} scroll {box.ScrollWidth:0.##} {box.ScrollHeight:0.##}"));
            foreach (var part in box.Fragments) text.Append(FormattableString.Invariant($" [{part.X:0.##} {part.BaselineY:0.##} {part.Width:0.##}]"));
            text.Append('\n');
            foreach (var child in box.Children) Add(child, depth + 1);
        }
        Add(root, 0);
        return text.ToString();
    }
}
