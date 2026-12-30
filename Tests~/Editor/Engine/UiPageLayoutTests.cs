using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Layout rules that need styles, boxes and fonts together.</summary>
internal sealed class UiPageLayoutTests
{
    /// <summary>Open.</summary>
    private static UiPage Open(string css, string body)
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>body {{ margin: 0 }} {css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        return page;
    }

    /// <summary>Box.</summary>
    private static LayoutBox Box(UiPage page, string id) => page.Document.GetElementById(id).GetBox();

    /// <summary>A renderer uploads by version, because a new colour keeps every count.</summary>
    [Test] public void ARecolouredBoxGivesTheDisplayListANewVersion()
    {
        var page = Open("div { height: 20px; background: #f00 }", "<div id=b></div>");
        var list = page.DisplayList;
        var (version, vertices, indices) = (list.Version, list.VertexCount, list.IndexCount);
        Assert.IsFalse(page.Update(0.1));
        Assert.AreEqual(version, list.Version, "nothing changed");
        page.Document.GetElementById("b").SetStyle("background", "#00f");
        Assert.IsTrue(page.Update(0.2));
        Assert.AreEqual((vertices, indices), (page.DisplayList.VertexCount, page.DisplayList.IndexCount));
        Assert.AreNotEqual(version, page.DisplayList.Version);
    }

    [Test] public void ButtonContentIsCentredVertically()
    {
        var page = Open("button { height: 100px; padding: 10px 0 30px; border: 0 } span { display: block; height: 20px }", "<button id=b><span id=s></span></button>");
        Assert.AreEqual(30f, Box(page, "s").Y);
        page.Document.GetElementById("b").SetStyle("height", "200px");
        page.Update(0);
        Assert.AreEqual(80f, Box(page, "s").Y);
    }

    /// <summary>Absolute boxes between inline ones keep their place in the paint order.</summary>
    [TestCase("<b class=a id=low></b>", "<p>text</p>")]
    [TestCase("<i id=low></i>", "<p>text</p>")]
    public void AbsoluteBoxesBetweenInlineOnesKeepTheirPlaceInThePaintOrder(string low, string block)
    {
        var page = Open("div { position: relative } p { margin: 0 } .a, #low::before { content: ''; position: absolute; left: 0; top: 0; width: 50px; height: 50px }",
            $"<div><i>{low}</i><i class=a id=top></i>{block}</div>");
        Assert.AreEqual("top", page.HitTest(10, 40).Id);
    }

    [Test] public void ButtonTextIsCentredVertically()
    {
        var text = Box(Open("button { height: 100px; padding: 0; border: 0; line-height: 20px }", "<button id=b>A</button>"), "b").Fragments.Single();
        Assert.AreEqual(50f, text.Top + text.Height / 2f, 1f);
    }

    [Test] public void AbsoluteContentOfButtonsKeepsItsInsets()
        => Assert.AreEqual(5f, Box(Open("button { position: relative; height: 100px; border: 0 } span { position: absolute; top: 5px }", "<button id=b>A<span id=s>x</span></button>"), "s").Y);

    [Test] public void OtherBoxesKeepTheirContentAtTheTop()
        => Assert.AreEqual(0f, Box(Open("div { height: 100px } span { display: block }", "<div id=b><span id=s>x</span></div>"), "s").Y);

    /// <summary>Measured in Edge.</summary>
    [TestCase("<div class=k></div>", 225f, 105f)]
    [TestCase("<div style='width: 60px'><div class=k></div></div>", 205f, 105f)]
    [TestCase("<div class=k style='margin-right: 7px; margin-bottom: 9px'></div>", 232f, 114f)]
    public void TheScrollSizeIncludesThePaddingAtTheEnd(string content, float width, float height)
    {
        var box = Box(Open(".s { width: 100px; height: 50px; overflow: auto; padding: 10px 20px 15px 5px } .k { width: 200px; height: 80px }", $"<div id=s class=s>{content}</div>"), "s");
        Assert.AreEqual((width, height), (box.ScrollWidth, box.ScrollHeight));
    }
}
