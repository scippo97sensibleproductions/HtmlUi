using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>A select on a whole page: opening, moving, choosing and closing with every kind of input, and where its list appears.</summary>
internal sealed class SelectInputTests
{
    private static readonly string[] ExpectedKeysOpenMoveAndChoose = new[] { "input s d", "change s d" };
    private static readonly string[] ExpectedTheMouseOpensAndChooses = new[] { "input s b", "change s b" };
    private const string Css = "body { margin: 0 } select { position: absolute; left: 100px; top: 100px; width: 200px; height: 30px; border: 0; padding: 0 }"
        + " ::picker(select) { border: 0 } option { height: 20px; padding: 0 } button { position: absolute; left: 600px; top: 100px; width: 100px; height: 30px }";

    private const string Select = "<select id=s><option id=a value=a>A</option><option id=b value=b>B</option><option id=c value=c disabled>C</option><option id=d value=d>D</option></select>";

    private readonly List<string> heard = [];

    private UiPage Open(string body, string css = "")
    {
        heard.Clear();
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{Css}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        foreach (string type in new[] { "input", "change", "cancel" })
            page.Document.Body.AddEventListener(type, e => heard.Add($"{type} {e.Target.Id} {e.Target.GetAttribute("value")}".TrimEnd()));
        return page;
    }

    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    private static bool IsOpen(UiPage page, string id = "s") => (Get(page, id).State & ElementState.Open) != 0;

    private static void Click(UiPage page, float x, float y)
    {
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.Update(0);
        page.PointerUp(0);
        page.Update(0);
    }

    /// <summary>Focuses the select and opens it with the submit key.</summary>
    private static void OpenWithKeys(UiPage page, string id = "s")
    {
        page.Focus(Get(page, id));
        Assert.AreEqual(id, page.FocusedElement?.Id);
        page.Submit();
        page.Update(0);
        Assert.IsTrue(IsOpen(page, id));
    }

    private static LayoutBox Picker(UiPage page) => page.RootBox.TopLayer.Single().Box;

    [Test] public void KeysOpenMoveAndChoose()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        Assert.AreEqual("a", page.FocusedElement.Id, "The list starts at the chosen option.");
        Assert.IsTrue(page.Navigate(NavDirection.Down));
        Assert.AreEqual("b", page.FocusedElement.Id);
        Assert.IsTrue(page.Navigate(NavDirection.Down));
        Assert.AreEqual("d", page.FocusedElement.Id, "A disabled option is passed over.");
        Assert.IsFalse(page.Navigate(NavDirection.Down));
        Assert.IsFalse(page.Navigate(NavDirection.Left));
        Assert.IsEmpty(heard, "Moving changes nothing.");
        page.Submit();
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("s", page.FocusedElement.Id);
        Assert.AreEqual("d", Get(page, "s").GetAttribute("value"));
        CollectionAssert.AreEqual(ExpectedKeysOpenMoveAndChoose, heard);
        Assert.IsEmpty(page.RootBox.TopLayer);
    }

    [Test] public void KeysOfOneFrameAreNotLost()
    {
        var page = Open(Select);
        page.Focus(Get(page, "s"));
        page.Submit();
        page.Navigate(NavDirection.Down);
        page.Update(0);
        Assert.AreEqual("b", page.FocusedElement.Id);
    }

    [Test] public void ChoosingTheSameOptionSendsNoEvents()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        page.Submit();
        Assert.IsFalse(IsOpen(page));
        Assert.IsEmpty(heard);
    }

    [Test] public void TheMouseOpensAndChooses()
    {
        var page = Open(Select);
        Click(page, 110, 110);
        Assert.IsTrue(IsOpen(page));
        page.PointerMove(110, 155);
        Assert.AreEqual("b", page.FocusedElement.Id, "The option under the mouse has the highlight.");
        Click(page, 110, 155);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("s", page.FocusedElement.Id);
        CollectionAssert.AreEqual(ExpectedTheMouseOpensAndChooses, heard);
    }

    [Test] public void ADisabledOptionCannotBeClicked()
    {
        var page = Open(Select);
        Click(page, 110, 110);
        Click(page, 110, 175);
        Assert.IsTrue(IsOpen(page));
        Assert.IsEmpty(heard);
    }

    [Test] public void ASecondClickCloses()
    {
        var page = Open(Select);
        Click(page, 110, 110);
        Click(page, 110, 110);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("s", page.FocusedElement.Id);
        Click(page, 110, 110);
        Assert.IsTrue(IsOpen(page));
    }

    [Test] public void AClickOnThePaddingOfTheListDoesNothing()
    {
        var page = Open(Select, "::picker(select) { padding: 10px }");
        Click(page, 110, 110);
        Click(page, 110, 135);
        Assert.IsTrue(IsOpen(page));
        Click(page, 110, 110);
        Assert.IsFalse(IsOpen(page));
    }

    [Test] public void AClickOutsideClosesAndStillCounts()
    {
        var page = Open(Select + "<button id=go>Go</button>");
        int clicks = 0;
        Get(page, "go").OnClick(() => clicks++);
        Click(page, 110, 110);
        Click(page, 900, 500);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("s", page.FocusedElement.Id);
        Click(page, 110, 110);
        Click(page, 610, 110);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("go", page.FocusedElement.Id);
        Assert.AreEqual(1, clicks);
        Assert.IsEmpty(heard);
    }

    [Test] public void CancelClosesTheListAndThenTheDialog()
    {
        var page = Open($"<dialog id=box open style='position: fixed; inset: 0; margin: 0; border: 0; padding: 0'>{Select}</dialog>");
        OpenWithKeys(page);
        page.Navigate(NavDirection.Down);
        Assert.IsTrue(page.Cancel());
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Assert.IsTrue(Get(page, "box").HasAttribute("open"));
        Assert.AreEqual("s", page.FocusedElement.Id);
        Assert.IsNull(Get(page, "s").GetAttribute("value"));
        Assert.IsEmpty(heard, "The dialog never hears of it.");
        page.Cancel();
        Assert.IsFalse(Get(page, "box").HasAttribute("open"));
    }

    [Test] public void ADialogKeepsSelectsBehindItClosed()
    {
        var page = Open(Select + "<dialog id=box open style='left: 500px'><button id=ok>OK</button></dialog>");
        Click(page, 110, 110);
        Assert.IsFalse(IsOpen(page));
    }

    [Test] public void ADialogThatOpensClosesTheListAndGivesTheFocusBackLater()
    {
        var page = Open(Select + "<dialog id=box><button id=ok>OK</button></dialog>");
        OpenWithKeys(page);
        Get(page, "box").SetAttribute("open", "");
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("ok", page.FocusedElement.Id);
        page.Cancel();
        page.Update(0);
        Assert.AreEqual("s", page.FocusedElement.Id);
    }

    [Test] public void ClosingTheDialogClosesTheListInIt()
    {
        var page = Open($"<button id=go>Go</button><dialog id=box>{Select}</dialog>");
        page.Focus(Get(page, "go"));
        Get(page, "box").SetAttribute("open", "");
        page.Update(0);
        OpenWithKeys(page);
        Get(page, "box").RemoveAttribute("open");
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("go", page.FocusedElement.Id);
        Assert.IsEmpty(page.RootBox.TopLayer);
    }

    [Test] public void TabLeavesWithoutAChoice()
    {
        var page = Open(Select + "<button id=go>Go</button>");
        OpenWithKeys(page);
        page.Navigate(NavDirection.Down);
        page.MoveFocus();
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("go", page.FocusedElement.Id, "Options are no stops for the Tab key.");
        Assert.IsEmpty(heard);
    }

    [Test] public void FocusFromCodeCloses()
    {
        var page = Open(Select + "<button id=go>Go</button>");
        OpenWithKeys(page);
        page.Focus(Get(page, "go"));
        Assert.IsFalse(IsOpen(page));
        Assert.AreEqual("go", page.FocusedElement.Id);
        OpenWithKeys(page);
        page.Blur();
        Assert.IsFalse(IsOpen(page));
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void ADisabledSelectStaysClosedAndOneThatGetsDisabledCloses()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        Get(page, "s").SetAttribute("disabled", "");
        page.Update(0);
        Assert.IsFalse(IsOpen(page));
        Click(page, 110, 110);
        Assert.IsFalse(IsOpen(page));
    }

    [Test] public void APreventedClickNeitherOpensNorChooses()
    {
        var page = Open(Select);
        void Prevent(UiEvent e) => e.PreventDefault();
        Get(page, "s").AddEventListener("click", Prevent);
        Click(page, 110, 110);
        Assert.IsFalse(IsOpen(page));
        Get(page, "s").RemoveEventListener("click", Prevent);
        Get(page, "b").AddEventListener("click", Prevent);
        Click(page, 110, 110);
        Click(page, 110, 155);
        Assert.IsTrue(IsOpen(page));
        Assert.IsEmpty(heard);
    }

    [Test] public void ALabelFocusesWithoutOpening()
    {
        var page = Open("<label for=s style='position: absolute; left: 0; top: 0; width: 50px; height: 20px'>L</label>" + Select);
        Click(page, 10, 10);
        Assert.AreEqual("s", page.FocusedElement.Id);
        Assert.IsFalse(IsOpen(page), "As in browsers.");
    }

    [Test] public void OptionsMayComeAndGoWhileTheListIsOpen()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        page.Navigate(NavDirection.Down);
        var added = page.Document.CreateElement("option");
        added.Id = "e";
        added.TextContent = "E";
        Get(page, "s").AppendChild(added);
        page.Update(0);
        Assert.AreEqual("b", page.FocusedElement.Id, "The highlight stays.");
        Assert.AreEqual(100f, Picker(page).Height);
        Get(page, "b").Remove();
        page.Update(0);
        Assert.IsTrue(IsOpen(page));
        Assert.AreEqual("a", page.FocusedElement.Id, "The highlight goes back to the chosen option.");
        Assert.AreEqual(80f, Picker(page).Height);
        Get(page, "s").InnerHtml = "";
        page.Update(0);
        Assert.IsTrue(IsOpen(page));
        Assert.AreEqual("s", page.FocusedElement.Id);
        page.Submit();
        Assert.IsFalse(IsOpen(page));
    }

    [Test] public void ARemovedSelectTakesItsListAway()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        Get(page, "s").Remove();
        page.Update(0);
        Assert.IsEmpty(page.RootBox.TopLayer);
        Assert.IsNull(page.FocusedElement);
        Assert.IsFalse(page.Cancel());
    }

    [Test] public void AHandlerMayRebuildTheListItWasChosenFrom()
    {
        var page = Open(Select);
        Get(page, "s").AddEventListener("change", e => e.Target.InnerHtml = "<option value=x>X</option>");
        OpenWithKeys(page);
        page.Navigate(NavDirection.Down);
        page.Submit();
        page.Update(0);
        Assert.AreEqual("x", SelectControl.ValueOf(Get(page, "s")));
        Assert.AreEqual("s", page.FocusedElement.Id);
    }

    [Test] public void TheListIsCutByNothingAroundIt()
    {
        var page = Open($"<div style='position: relative; overflow: hidden; width: 400px; height: 140px; clip-path: polygon(0 0, 100% 0, 100% 100%, 0 100%); opacity: .5'>{Select}</div>"
            + "<div id=over style='position: absolute; z-index: 99; left: 0; top: 0; width: 500px; height: 600px; pointer-events: none; background: red'></div>",
            "::picker(select) { background: #00ff00 } option, option:focus { background: #00ff00; color: transparent; outline: 0 }");
        OpenWithKeys(page);
        Assert.AreEqual("d", page.HitTest(110, 195)?.Id, "Below the edge of the box that clips.");
        var last = page.DisplayList.Batches[^1];
        var vertex = page.DisplayList.Vertices[page.DisplayList.Indices[last.IndexStart + last.IndexCount - 1]];
        Assert.AreEqual((0f, 1f, 0f, 1f), (vertex.R, vertex.G, vertex.B, vertex.A), "Above the highest z-index, and not half transparent.");
    }

    [Test] public void TheListFlipsAndFollowsScrolling()
    {
        var page = Open($"<div id=view style='position: relative; overflow: auto; width: 500px; height: 600px'><div style='height: 2000px'></div>{Select}</div>", "select { top: 560px }");
        OpenWithKeys(page);
        Assert.AreEqual((100f, 480f, 80f), (Picker(page).X, Picker(page).Y, Picker(page).Height), "Above, because there is no room below.");
        page.PointerMove(400, 300);
        page.Wheel(0, 300);
        page.Update(0);
        Assert.AreEqual(290f, Picker(page).Y, "Below again, at the place the select scrolled to.");
        Assert.AreEqual("a", page.HitTest(110, 295)?.Id);
    }

    [Test] public void ALongListScrollsToTheHighlight()
    {
        string options = string.Concat(Enumerable.Range(0, 60).Select(i => $"<option id=o{i} value={i}>{i}</option>"));
        var page = Open($"<select id=s value=50>{options}</select>");
        OpenWithKeys(page);
        var picker = Picker(page);
        Assert.AreEqual((130f, 470f), (picker.Y, picker.Height));
        Assert.AreEqual("o50", page.FocusedElement.Id);
        Assert.AreEqual(51 * 20f - 470f, picker.ScrollY);
        page.Navigate(NavDirection.Down);
        page.Update(0);
        Assert.AreEqual(52 * 20f - 470f, Picker(page).ScrollY);
        // A new layout keeps the place.
        Get(page, "o3").TextContent = "changed";
        page.Update(0);
        Assert.AreEqual(52 * 20f - 470f, Picker(page).ScrollY);
        page.PointerMove(110, 200);
        page.Wheel(0, -2000);
        page.Update(0);
        Assert.AreEqual(0f, Picker(page).ScrollY);
    }

    [Test] public void TheScrollbarOfTheListCanBeDragged()
    {
        string options = string.Concat(Enumerable.Range(0, 60).Select(i => $"<option value={i}>{i}</option>"));
        var page = Open($"<select id=s>{options}</select>", "::picker(select) { height: 200px; padding-right: 20px }");
        OpenWithKeys(page);
        page.PointerMove(297, 140);
        page.PointerDown(0);
        Assert.IsTrue(page.IsDragging);
        page.PointerMove(297, 400);
        page.PointerUp(0);
        page.Update(0);
        Assert.AreEqual(1000f, Picker(page).ScrollY);
        Assert.IsTrue(IsOpen(page));
    }

    [Test] public void TheListIsAsWideAsTheSelectOrItsContent()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        Assert.AreEqual(200f, Picker(page).Width);
        page.Cancel();
        Get(page, "b").SetStyle("width", "340px");
        OpenWithKeys(page);
        Assert.AreEqual(340f, Picker(page).Width);
    }

    [Test] public void AChoiceNeverResizesTheSelect()
    {
        var page = Open("<select id=s><option value=1>I</option><option value=2>A much longer option</option></select>", "select { width: auto }");
        float width = Get(page, "s").GetBox().Width;
        Get(page, "s").SetAttribute("value", "2");
        page.Update(0);
        Assert.AreEqual(width, Get(page, "s").GetBox().Width);
        Assert.AreEqual("2", SelectControl.ValueOf(Get(page, "s")));
    }

    [Test] public void ANarrowSelectKeepsOneLine()
    {
        var page = Open("<select id=s><option>A text that is much too long</option></select>", "select { width: 60px; height: auto }");
        float height = Get(page, "s").GetBox().Height;
        Get(page, "s").SetStyle("width", "600px");
        page.Update(0);
        Assert.AreEqual(Get(page, "s").GetBox().Height, height);
    }

    [Test] public void AllPartsHaveStyles()
    {
        var page = Open(Select, "select:open { color: #ff0000 } select::picker(select) { color: #00ff00 } select::picker-icon { width: 40px } option:checked { color: #0000ff }");
        OpenWithKeys(page);
        page.Navigate(NavDirection.Down);
        page.Update(0);
        var select = ElementStyles.Find(Get(page, "s"));
        Assert.AreEqual(1f, select.Main.Color.R);
        Assert.AreEqual(1f, select.Picker.Color.G);
        Assert.AreEqual(40f, select.PickerIcon.Width.Px);
        Assert.AreEqual(1f, ElementStyles.Find(Get(page, "a")).Main.Color.B, ":checked");
        Assert.AreEqual(1f, ElementStyles.Find(Get(page, "d")).Main.Color.G, "Options inherit from the list.");
        page.Cancel();
        page.Update(0);
        Assert.AreEqual(0f, select.Main.Color.R);
    }

    [Test] public void DirectionsReachAClosedSelect()
    {
        var page = Open(Select + "<button id=go>Go</button>");
        page.Focus(Get(page, "go"));
        page.Navigate(NavDirection.Left);
        Assert.AreEqual("s", page.FocusedElement.Id);
        page.Navigate(NavDirection.Right);
        Assert.AreEqual("go", page.FocusedElement.Id);
    }

    [Test] public void ARestingOpenListCostsNothing()
    {
        var page = Open(Select);
        OpenWithKeys(page);
        page.Update(1);
        Assert.IsFalse(page.Update(2));
    }
}
