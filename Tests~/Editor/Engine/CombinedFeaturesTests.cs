using System;
using System.IO;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Tests.Conformance;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Features that share input or painting keep out of each other's way.</summary>
internal sealed class CombinedFeaturesTests
{
    private const string Card = "<div id=card draggable=true tabindex=0 style='width: 200px; height: 100px; opacity: .5'>"
        + "<select id=mode style='width: 120px; height: 30px'><option>A</option><option id=b>B</option><option>C</option></select></div>";

    private static UiPage Open(string body)
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>body {{ margin: 0 }}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items);
        return page;
    }

    private static (float X, float Y) CentreOf(UiPage page, string id)
    {
        var element = page.Document.GetElementById(id);
        var boxes = new System.Collections.Generic.List<(LayoutBox Box, PageRect Bounds)>();
        BoxBounds.Collect(PaintOrder.Of(page.RootBox), boxes);
        var bounds = boxes.First(b => b.Box.Element == element).Bounds;
        return (bounds.CenterX, bounds.CenterY);
    }

    private static UiPage OpenList()
    {
        var page = Open(Card);
        Assert.IsTrue(page.Focus(page.Document.GetElementById("mode")));
        Assert.IsTrue(page.Submit());
        page.Update(0);
        return page;
    }

    [Test]
    public void PressInAnOpenListDoesNotDragTheCardAroundIt()
    {
        var page = OpenList();
        var (x, y) = CentreOf(page, "b");
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerMove(x + 8, y);
        page.Update(0);
        Assert.IsNull(page.DraggedElement);
        page.PointerUp(0);
        page.Update(0);
        Assert.AreEqual("B", page.Document.GetElementById("mode").GetAttribute("value"));
    }

    [Test]
    public void GrabKeyInAnOpenListDoesNothing()
    {
        var page = OpenList();
        Assert.IsFalse(page.Grab());
        Assert.IsNull(page.DraggedElement);
        Assert.IsTrue(page.Cancel(), "closes the list");
        page.Update(0);
        Assert.IsTrue(page.Grab(), "and then the card can be picked up");
        Assert.IsTrue(page.Cancel());
        Assert.IsNull(page.DraggedElement);
    }

    /// <summary>The list hangs below a half transparent card, and its frame is drawn completely and at full strength.</summary>
    [Test]
    public void ListOfAFadedSelectIsNotFaded()
    {
        var page = OpenList();
        var order = PaintOrder.Of(page.RootBox);
        int picker = order.Sequence.Steps.FindIndex(step => step.Box.Kind == BoxKind.Picker);
        Assert.GreaterOrEqual(picker, 0);
        Assert.AreEqual(1, order.Sequence.Groups.Count);
        Assert.LessOrEqual(order.Sequence.Groups[0].EndStep, picker);
    }

    /// <summary>Each example page is shown without a message.</summary>
    [Test]
    public void ExamplePagesHaveNoDiagnostics()
    {
        string folder = Path.GetFullPath(Path.Combine(BrowserPage.Folder, "../../../../Documentation~/examples"));
        var pages = Directory.GetFiles(folder, "*.html").Select(Path.GetFileName).ToArray();
        Assert.GreaterOrEqual(pages.Length, 7);
        foreach (string name in pages)
        {
            var page = UiPage.Load(name, new FolderLoader(folder), new NoImages());
            page.SetViewport(1920, 1080);
            page.Update(0);
            page.Update(1);
            Assert.IsEmpty(page.Diagnostics.Items, name);
            Assert.Greater(page.DisplayList.VertexCount, 0, name);
        }
    }
}
