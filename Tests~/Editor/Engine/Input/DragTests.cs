using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Drag and drop on whole pages, by pointer and by keys.</summary>
internal sealed class DragTests
{
    private static readonly string[] ExpectedAMouseDragSendsItsEventsInOrder = new[] { "dragstart sword", "dragenter sword", "dragover sword", "dragenter two", "dragleave sword", "dragover two", "drop two", "dragend sword" };
    private static readonly string[] ExpectedEventsTellWhatIsDraggedAndWhere = new[] { "sword 250 50", "sword True two" };
    private static readonly string[] ExpectedASmallMoveIsStillAClick = new[] { "click sword" };
    private static readonly string[] ExpectedAPreventedDragstartLeavesTheClick = new[] { "dragstart sword", "click sword" };
    private static readonly string[] ExpectedATargetThatDoesNotAcceptGetsNoDrop = new[] { "dragstart sword", "dragenter three", "dragover three", "dragleave three", "dragend sword" };
    private static readonly string[] ExpectedEscapeCancelsOnlyTheDrag = new[] { "dragstart sword", "dragenter two", "dragover two", "dragleave two", "dragend sword" };
    private static readonly string[] ExpectedADisabledTargetGetsNothing = new[] { "dragstart sword", "dragend sword" };
    private static readonly string[] ExpectedAGamepadCarriesAnElementToAnotherSlot = new[] { "dragstart sword", "dragenter one", "dragover one", "dragenter two", "dragleave one", "dragover two", "drop two", "dragend sword" };
    private static readonly string[] ExpectedPointermoveTellsThePlaceOnlyWhenThePointerMoves = new[] { "sword 50 50 -1", "two 250 50 -1" };
    private const string Css = "body { margin: 0 } .slot { position: absolute; top: 0; width: 100px; height: 100px; overflow: hidden }"
        + " #one { left: 0 } #two { left: 200px } #three { left: 400px } .item { width: 60px; height: 60px; margin: 20px; border: 0; padding: 0 }";

    private const string Slots = "<div id=one class=slot tabindex=-1><div id=sword class=item draggable=true tabindex=0>S</div></div>"
        + "<div id=two class=slot tabindex=-1></div><div id=three class=slot tabindex=-1></div><button id=other style='position: absolute; left: 0; top: 300px'>O</button>";

    private readonly List<string> log = [];

    /// <summary>Opens a page whose slots one and two accept drops and logs all events of a drag.</summary>
    private UiPage Open(string body = Slots, string css = "")
    {
        log.Clear();
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{Css}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        foreach (string type in new[] { "click", "dragstart", "dragenter", "dragleave", "drop", "dragend" })
            page.Document.Body.AddEventListener(type, e => log.Add($"{type} {e.Target.Id}"));
        // A dragover listener makes everything inside a place to drop, so only the slots have one.
        foreach (var slot in page.Document.QuerySelectorAll(".slot")) slot.AddEventListener("dragover", e => log.Add($"dragover {e.Target.Id}"));
        foreach (string id in new[] { "one", "two" })
            if (Get(page, id) is { } slot) slot.AddEventListener("dragover", e => e.PreventDefault());
        Assert.IsEmpty(page.Diagnostics.Items);
        return page;
    }

    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    private static void Move(UiPage page, float x, float y)
    {
        page.PointerMove(x, y);
        page.Update(0);
    }

    /// <summary>Presses the sword and moves it to a point.</summary>
    private static void DragTo(UiPage page, float x, float y)
    {
        Move(page, 50, 50);
        page.PointerDown(0);
        Move(page, x, y);
    }

    private static void Release(UiPage page)
    {
        page.PointerUp(0);
        page.Update(0);
    }

    /// <summary>The copy that follows the pointer, or null.</summary>
    private static Element Picture(UiPage page) => page.Document.Elements.FirstOrDefault(e => (e.State & ElementState.DragImage) != 0);

    private static PageRect BoundsOf(UiPage page, Element element)
    {
        var boxes = new List<(LayoutBox Box, PageRect Bounds)>();
        BoxBounds.Collect(PaintOrder.Of(page.RootBox), boxes);
        return boxes.Single(b => b.Box.Element == element && b.Box.Kind == BoxKind.Element).Bounds;
    }

    private static void AssertNoTraces(UiPage page)
    {
        Assert.IsNull(page.DraggedElement);
        Assert.IsFalse(page.IsDragging);
        Assert.IsNull(Picture(page));
        Assert.IsFalse(page.Document.Elements.Any(e => (e.State & (ElementState.Dragging | ElementState.DragOver | ElementState.Active)) != 0));
    }

    [Test] public void AMouseDragSendsItsEventsInOrder()
    {
        var page = Open();
        DragTo(page, 60, 50);
        Move(page, 250, 50);
        Release(page);
        Assert.AreEqual(ExpectedAMouseDragSendsItsEventsInOrder, log);
        AssertNoTraces(page);
    }

    [Test] public void EventsTellWhatIsDraggedAndWhere()
    {
        var page = Open();
        page.SetViewport(2000, 1200);
        page.Update(0);
        var seen = new List<string>();
        Get(page, "two").AddEventListener("drop", e => { seen.Add($"{e.Dragged.Id} {e.X} {e.Y}"); e.CurrentTarget.AppendChild(e.Dragged); });
        Get(page, "sword").AddEventListener("dragend", e => seen.Add($"{e.Dragged.Id} {e.Dropped} {e.Target.ParentElement.Id}"));
        page.PointerMove(100, 100);
        page.PointerDown(0);
        page.PointerMove(500, 100);
        Assert.AreEqual("sword", page.DraggedElement.Id);
        Assert.IsTrue(page.IsDragging);
        Release(page);
        Assert.AreEqual(ExpectedEventsTellWhatIsDraggedAndWhere, seen);
    }

    [Test] public void ASmallMoveIsStillAClick()
    {
        var page = Open("<div id=one class=slot><button id=sword class=item draggable=true>S</button></div>");
        DragTo(page, 52, 52);
        Assert.IsNull(page.DraggedElement);
        Release(page);
        Assert.AreEqual(ExpectedASmallMoveIsStillAClick, log);
    }

    [Test] public void ADragThatEndsWhereItBeganIsNoClick()
    {
        var page = Open("<div id=one class=slot><button id=sword class=item draggable=true>S</button></div>");
        DragTo(page, 70, 50);
        Assert.AreEqual(ElementState.None, Get(page, "sword").State & (ElementState.Active | ElementState.Hover));
        Move(page, 50, 50);
        Release(page);
        Assert.IsFalse(log.Contains("click sword"));
        Assert.AreNotEqual(ElementState.None, Get(page, "sword").State & ElementState.Hover, "The pointer is over it again.");
    }

    [Test] public void APreventedDragstartLeavesTheClick()
    {
        var page = Open();
        Get(page, "sword").AddEventListener("dragstart", e => e.PreventDefault());
        DragTo(page, 60, 50);
        Move(page, 65, 50);
        Release(page);
        Assert.AreEqual(ExpectedAPreventedDragstartLeavesTheClick, log);
        AssertNoTraces(page);
    }

    [Test] public void ATargetThatDoesNotAcceptGetsNoDrop()
    {
        var page = Open();
        bool? dropped = null;
        Get(page, "sword").AddEventListener("dragend", e => dropped = e.Dropped);
        DragTo(page, 450, 50);
        Assert.IsFalse(Get(page, "three").State.HasFlag(ElementState.DragOver));
        Release(page);
        Assert.AreEqual(ExpectedATargetThatDoesNotAcceptGetsNoDrop, log);
        Assert.IsFalse(dropped);
    }

    [Test] public void AcceptanceIsAskedAgainOnEveryMove()
    {
        var page = Open();
        bool accepts = true;
        Get(page, "three").AddEventListener("dragover", e => { if (accepts) e.PreventDefault(); });
        DragTo(page, 450, 50);
        Assert.IsTrue(Get(page, "three").State.HasFlag(ElementState.DragOver));
        accepts = false;
        Move(page, 451, 50);
        Assert.IsFalse(Get(page, "three").State.HasFlag(ElementState.DragOver));
        Release(page);
        Assert.IsFalse(log.Contains("drop three"));
    }

    [Test] public void OneListenerOnTheParentMarksTheSlotToo()
    {
        var page = Open("<div id=bag><div id=one class=slot><div id=sword class=item draggable=true>S</div></div><div id=five class=slot style='left: 600px'></div></div>");
        Get(page, "bag").AddEventListener("dragover", e => e.PreventDefault());
        DragTo(page, 650, 50);
        Assert.IsTrue(page.Document.QuerySelector("#five:drag-over") != null);
        Assert.IsTrue(page.Document.QuerySelector("#bag:drag-over") != null);
        Assert.IsNull(page.Document.QuerySelector("body:drag-over"));
        Assert.IsNull(page.Document.QuerySelector("#one:drag-over"));
    }

    [Test] public void ThePictureFollowsThePointerUnclippedInItsOwnLook()
    {
        var page = Open(css: " #one > .item:first-child { background: #ff0000; color: #00ff00 } #one { color: blue } .item:dragging { opacity: 0.25 } :drag-image { opacity: 0.75; scale: 1 }");
        DragTo(page, 700, 400);
        var picture = Picture(page);
        Assert.AreEqual(new PageRect(670, 370, 60, 60), BoundsOf(page, picture), "It was grabbed in its middle.");
        var style = ElementStyles.Of(picture).Main;
        Assert.AreEqual(Color4.FromHex(0xff0000), style.BackgroundColor);
        Assert.AreEqual(Color4.FromHex(0x00ff00), style.Color);
        Assert.AreEqual(0.75f, style.Opacity, 0.001f);
        Assert.AreEqual(0.25f, ElementStyles.Of(Get(page, "sword")).Main.Opacity, 0.001f);
        Assert.AreEqual(Get(page, "sword"), page.Document.QuerySelectorAll(".item").Single(), "The copy is no part of the page.");
        Assert.AreEqual(Get(page, "sword").ParentElement.Id, "one");
        Assert.AreEqual(page.Document.Body, page.HitTest(700, 400) ?? page.Document.Body, "The copy is not in the way.");
        page.Update(0);
        Assert.IsFalse(page.Update(0), "A resting drag costs nothing.");
    }

    [Test] public void ThePictureInheritsWhatTheOriginalInherits()
    {
        var page = Open(css: " #one { --edge: 3px; color: #123456 } .item { border-left: var(--edge) solid red }");
        DragTo(page, 700, 400);
        var style = ElementStyles.Of(Picture(page)).Main;
        Assert.AreEqual(Color4.FromHex(0x123456), style.Color);
        Assert.AreEqual(3f, style.BorderWidth.Left);
    }

    [Test] public void EscapeCancelsOnlyTheDrag()
    {
        var page = Open("<dialog open id=bag style='position: fixed; inset: 0; margin: 0; padding: 0; border: 0'><div id=one class=slot><div id=sword class=item draggable=true tabindex=0>S</div></div><div id=two class=slot></div></dialog>");
        DragTo(page, 250, 50);
        Assert.IsTrue(page.Cancel());
        page.Update(0);
        Assert.IsTrue(Get(page, "bag").HasAttribute("open"));
        Assert.AreEqual(ExpectedEscapeCancelsOnlyTheDrag, log);
        AssertNoTraces(page);
        Release(page);
        Assert.IsFalse(log.Any(e => e.StartsWith("click", StringComparison.Ordinal) || e.StartsWith("drop", StringComparison.Ordinal)), "The held button does nothing any more.");
        page.Cancel();
        Assert.IsFalse(Get(page, "bag").HasAttribute("open"));
    }

    [Test] public void RemovingTheDraggedElementEndsTheDrag()
    {
        var page = Open();
        int ends = 0;
        var sword = Get(page, "sword");
        sword.AddEventListener("dragend", e => ends += e.Dropped ? 100 : 1);
        DragTo(page, 250, 50);
        sword.Remove();
        page.Update(0);
        Assert.AreEqual(1, ends);
        AssertNoTraces(page);
        Release(page);
        Assert.IsFalse(log.Contains("drop two"));
        Assert.IsNull(page.Document.GetElementById("sword"));
    }

    [Test] public void RemovingTheTargetLooksAgainAtWhatIsThere()
    {
        var page = Open();
        DragTo(page, 250, 50);
        Get(page, "two").Remove();
        page.Update(0);
        Release(page);
        Assert.IsFalse(log.Contains("drop two"));
        Assert.AreEqual("dragend sword", log[^1]);
        AssertNoTraces(page);
    }

    [Test] public void TheDraggedElementMayBeRemovedWhenItStarts()
    {
        var page = Open();
        Get(page, "sword").AddEventListener("dragstart", e => e.Target.Remove());
        Assert.DoesNotThrow(() => { DragTo(page, 250, 50); Release(page); });
        AssertNoTraces(page);
    }

    [Test] public void ADialogEndsTheDragBehindIt()
    {
        var page = Open(Slots + "<dialog id=ask><button id=yes>Yes</button></dialog>");
        DragTo(page, 250, 50);
        Get(page, "ask").SetAttribute("open", "");
        page.Update(0);
        AssertNoTraces(page);
        Assert.AreEqual("dragend sword", log[^1]);
    }

    [Test] public void ALeavingPointerEndsTheDrag()
    {
        var page = Open();
        DragTo(page, 250, 50);
        page.PointerMove(-50, 5000);
        Assert.IsTrue(page.IsDragging, "Outside the window the drag goes on.");
        page.PointerLeave();
        page.Update(0);
        AssertNoTraces(page);
        Assert.AreEqual("dragend sword", log[^1]);
    }

    [TestCase("draggable=true disabled")]
    [TestCase("draggable=false")]
    [TestCase("draggable")]
    public void OnlyAnEnabledDraggableMoves(string attributes)
    {
        var page = Open($"<div id=one class=slot><div id=sword class=item {attributes}>S</div></div>");
        DragTo(page, 250, 50);
        Assert.IsFalse(log.Any(e => e.StartsWith("drag", StringComparison.Ordinal)));
    }

    [Test] public void ADisabledTargetGetsNothing()
    {
        var page = Open();
        Get(page, "two").SetAttribute("disabled", "");
        DragTo(page, 250, 50);
        Release(page);
        Assert.AreEqual(ExpectedADisabledTargetGetsNothing, log);
    }

    [Test] public void DisablingTheDraggedElementEndsTheDrag()
    {
        var page = Open();
        DragTo(page, 250, 50);
        Get(page, "sword").SetAttribute("disabled", "");
        page.Update(0);
        AssertNoTraces(page);
    }

    [Test] public void ASliderInsideADraggableStillSlides()
    {
        var page = Open("<div id=one class=slot><div id=sword class=item draggable=true><input id=volume type=range style='width: 60px; height: 40px; margin: 0'></div></div>");
        DragTo(page, 75, 50);
        Assert.IsNull(page.DraggedElement);
        Assert.AreNotEqual("50", Get(page, "volume").GetAttribute("value") ?? "50");
        Release(page);
        Assert.IsFalse(log.Any(e => e.StartsWith("drag", StringComparison.Ordinal)));
    }

    [Test] public void TextInsideADraggableIsStillSelected()
    {
        var page = Open("<div id=one class=slot><div id=sword class=item draggable=true><input id=name value=Hello style='width: 50px'></div></div>");
        Move(page, 25, 30);
        page.PointerDown(0);
        Move(page, 75, 30);
        Assert.IsNull(page.DraggedElement);
        Assert.AreEqual("Hello", page.SelectedText);
    }

    [Test] public void AnotherButtonDoesNotDisturbTheDrag()
    {
        var page = Open();
        DragTo(page, 250, 50);
        page.PointerDown(1);
        page.PointerUp(1);
        Assert.IsTrue(page.IsDragging);
        Assert.IsFalse(page.Submit() && log.Any(e => e.StartsWith("click", StringComparison.Ordinal)));
        Release(page);
        Assert.AreEqual("drop two", log[^2]);
    }

    [Test] public void TheWheelScrollsWhatIsUnderTheDrag()
    {
        var page = Open("<div id=one class=slot><div id=sword class=item draggable=true>S</div></div><div id=list class=slot style='left: 200px; overflow: auto'><div id=top style='height: 100px'></div><div id=bottom style='height: 300px'></div></div>");
        DragTo(page, 250, 50);
        page.Wheel(0, 100);
        page.Update(0);
        Assert.IsTrue(log.Contains("dragenter bottom"));
    }

    [Test] public void AGamepadCarriesAnElementToAnotherSlot()
    {
        var page = Open();
        Get(page, "two").AddEventListener("drop", e => e.CurrentTarget.AppendChild(e.Dragged));
        page.Navigate(NavDirection.Down);
        Assert.AreEqual("sword", page.FocusedElement.Id, "Empty places with tabindex -1 are no stops without a drag.");
        Assert.IsTrue(page.Grab());
        page.Update(0);
        Assert.AreEqual("one", page.FocusedElement.Id);
        Assert.AreEqual(new PageRect(32, 8, 60, 60), BoundsOf(page, Picture(page)));
        Assert.IsFalse(page.Navigate(NavDirection.Down), "The other button is no place for it.");
        Assert.IsTrue(page.Navigate(NavDirection.Right));
        page.Update(0);
        Assert.AreEqual(new PageRect(232, 8, 60, 60), BoundsOf(page, Picture(page)));
        Assert.IsTrue(page.Document.QuerySelector("#two:drag-over") != null);
        Assert.IsTrue(page.Submit());
        page.Update(0);
        Assert.AreEqual(ExpectedAGamepadCarriesAnElementToAnotherSlot, log);
        Assert.AreEqual("two", Get(page, "sword").ParentElement.Id);
        Assert.AreEqual("sword", page.FocusedElement.Id, "The focus goes with the element.");
        AssertNoTraces(page);
        Assert.IsTrue(page.Navigate(NavDirection.Down));
        Assert.AreEqual("other", page.FocusedElement.Id);
    }

    [Test] public void AGamepadCanGiveUpOrBeRefused()
    {
        var page = Open();
        page.Focus(Get(page, "sword"));
        page.Grab();
        page.MoveFocus();
        Assert.AreEqual("two", page.FocusedElement.Id);
        Assert.IsTrue(page.Cancel());
        page.Update(0);
        Assert.AreEqual("sword", page.FocusedElement.Id);
        AssertNoTraces(page);

        page.Grab();
        page.MoveFocus(backwards: true);
        Assert.AreEqual("three", page.FocusedElement.Id);
        Assert.IsTrue(page.Grab(), "The grab key puts down as well.");
        page.Update(0);
        Assert.AreEqual("sword", page.FocusedElement.Id);
        Assert.IsFalse(log.Any(e => e.StartsWith("drop", StringComparison.Ordinal)));
        AssertNoTraces(page);
    }

    [Test] public void SubmitStillClicksADraggableButton()
    {
        var page = Open("<div id=one class=slot><button id=sword class=item draggable=true>S</button></div>");
        page.Focus(Get(page, "sword"));
        page.Submit();
        Assert.AreEqual(ExpectedASmallMoveIsStillAClick, log);
        Assert.IsTrue(page.Grab());
        page.Submit();
        Assert.AreEqual(1, log.Count(e => e.StartsWith("click", StringComparison.Ordinal)));
    }

    [Test] public void AFocusableSlotGrabsWhatIsInIt()
    {
        var page = Open(Slots.Replace("tabindex=-1", "tabindex=0", StringComparison.Ordinal).Replace("draggable=true tabindex=0", "draggable=true", StringComparison.Ordinal));
        page.Focus(Get(page, "two"));
        Assert.IsFalse(page.Grab());
        page.Focus(Get(page, "one"));
        Assert.IsTrue(page.Grab());
        Assert.AreEqual("sword", page.DraggedElement.Id);
    }

    [Test] public void APressEndsACarryAndMovingTheMouseDoesNot()
    {
        var page = Open();
        page.Focus(Get(page, "sword"));
        page.Grab();
        Move(page, 10, 310);
        Assert.IsNotNull(page.DraggedElement);
        page.PointerDown(0);
        AssertNoTracesExceptPress(page);
        page.PointerUp(0);
        Assert.AreEqual("click other", log[^1]);
    }

    private static void AssertNoTracesExceptPress(UiPage page)
    {
        Assert.IsNull(page.DraggedElement);
        Assert.IsNull(Picture(page));
    }

    [Test] public void RemovingTheCarriedElementOrItsPlaceIsSafe()
    {
        var page = Open();
        page.Focus(Get(page, "sword"));
        page.Grab();
        page.Navigate(NavDirection.Right);
        Get(page, "two").Remove();
        page.Update(0);
        Assert.IsNotNull(page.DraggedElement);
        Assert.IsTrue(page.Navigate(NavDirection.Right));
        Get(page, "sword").Remove();
        page.Update(0);
        AssertNoTraces(page);
        Assert.AreEqual("dragleave three", log[^1], "dragend goes to the removed element, which has no parents any more.");
    }

    [Test] public void AListenerThatMovesTheFocusHasTheLastWord()
    {
        var page = Open();
        Get(page, "two").AddEventListener("drop", _ => page.Focus(Get(page, "other")));
        page.Focus(Get(page, "sword"));
        page.Grab();
        page.Navigate(NavDirection.Right);
        page.Submit();
        page.Update(0);
        Assert.AreEqual("other", page.FocusedElement.Id);
    }

    [Test] public void PointermoveTellsThePlaceOnlyWhenThePointerMoves()
    {
        var page = Open();
        var seen = new List<string>();
        page.Document.Body.AddEventListener("pointermove", e => seen.Add($"{e.Target.Id} {e.X} {e.Y} {e.Button}"));
        page.SetViewport(2000, 1200);
        page.Update(0);
        page.PointerMove(100, 100);
        page.PointerMove(100, 100);
        Get(page, "two").SetStyle("color", "red");
        page.Update(0);
        page.PointerMove(500, 100);
        Assert.AreEqual(ExpectedPointermoveTellsThePlaceOnlyWhenThePointerMoves, seen);
    }
}
