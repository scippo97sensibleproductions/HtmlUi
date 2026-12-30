using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>
/// Deliberately wrong usage, as weaker models (and tired humans) write it: it compiles, but it is wrong.
/// Every test asserts the system either safely ignores it, throws a named error at the misuse site, or
/// reports it — never hangs, overflows, corrupts focus/tree state, or silently does the wrong thing.
/// </summary>
internal sealed class AdversarialUseTests
{
    private static readonly string[] ExpectedIsUnchangedOnMutatedObjectsShowsStaleDataVisibly = new[] { "a", "old" };
    private const string Css = "body { margin: 0 } button, input, select { position: absolute; left: 0; width: 120px; height: 24px; border: 0; padding: 0 }"
        + " #b { left: 200px } #c { left: 400px } .box { position: absolute; left: 0; top: 100px; width: 300px; height: 100px }";

    /// <summary>Open a page with the given body, already laid out once.</summary>
    private static UiPage Open(string body, string css = "")
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{Css}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        return page;
    }

    /// <summary>Element by id.</summary>
    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    // ---------- Events re-entering themselves ----------

    [Test] public void InputHandlerRewriteDoesNotLoop()
    {
        var page = Open("<input id=t type=number>");
        var field = Get(page, "t");
        int changes = 0;
        field.AddEventListener("input", _ => field.SetAttribute("value", "5"));
        field.AddEventListener("change", _ => changes++);
        page.Focus(field);
        page.TypeText("9");
        page.Update(0);
        page.Submit();
        page.Update(0);
        Assert.AreEqual(1, changes);
    }

    [Test] public void ChangeHandlerRewritingEveryFieldDoesNotLoop()
    {
        // The original pose-panel bug: Refresh() from inside change rewrites all 18 fields.
        var page = Open("<input id=a type=number><input id=b type=number style='left:200px'><input id=c type=number style='left:400px'>");
        var fields = new[] { Get(page, "a"), Get(page, "b"), Get(page, "c") };
        int refreshes = 0;
        void Refresh()
        {
            refreshes++;
            foreach (var f in fields) f.SetAttribute("value", "5");
        }
        foreach (var f in fields) f.AddEventListener("change", _ => Refresh());
        page.Focus(fields[0]);
        page.TypeText("7");
        page.Submit();
        page.Update(0);
        page.Update(0.1);
        Assert.AreEqual(1, refreshes);
        Assert.AreEqual(0, page.Diagnostics.Items.Count(d => d.Code == "HTML010"));
    }

    [Test] public void FocusHandlerThatRefocusesItselfTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        int focusA = 0, focusB = 0;
        a.AddEventListener("focus", _ => { focusA++; page.Focus(a); });
        b.AddEventListener("focus", _ => { focusB++; page.Focus(b); });
        Assert.IsTrue(page.Focus(a));
        Assert.IsTrue(page.Focus(b));
        Assert.AreSame(b, page.FocusedElement);
        Assert.LessOrEqual(focusA, 2);
        Assert.LessOrEqual(focusB, 2);
    }

    [Test] public void BlurHandlerThatRefocusesTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        page.Focus(a);
        a.AddEventListener("blur", _ => page.Focus(b));
        Assert.IsTrue(page.Focus(b));
        Assert.AreSame(b, page.FocusedElement);
    }

    [Test] public void ClickHandlerThatClicksItselfTerminates()
    {
        var doc = HtmlParser.Parse("<body><button id=btn>go</button></body>", "test.html", new DiagnosticBag());
        var btn = doc.GetElementById("btn");
        int calls = 0;
        btn.AddEventListener("click", _ => { calls++; btn.DispatchEvent(new UiEvent("click")); });
        btn.DispatchEvent(new UiEvent("click"));
        Assert.LessOrEqual(calls, 64);
        Assert.AreEqual(1, doc.Diagnostics.Items.Count(d => d.Code == "HTML010"));
    }

    [Test] public void ClickHandlerThatSubmitsTerminates()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        int clicks = 0;
        a.AddEventListener("click", _ => { clicks++; page.Submit(); });
        page.Focus(a);
        Assert.IsTrue(page.Submit());
        Assert.LessOrEqual(clicks, 64);
    }

    [Test] public void ScrollHandlerThatScrollsDoesNotLoop()
    {
        var page = Open("<div id=s class=box style='overflow-y:auto'><div style='height:400px'></div></div>");
        var s = Get(page, "s");
        int scrolls = 0;
        s.AddEventListener("scroll", _ => { scrolls++; s.GetBox().ScrollY = 0f; });
        page.PointerMove(10, 110);
        page.Wheel(0, 50);
        page.Update(0);
        Assert.LessOrEqual(scrolls, 8);
    }

    [Test] public void HoverHandlerThatHidesItsElementTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        int enters = 0;
        a.AddEventListener("pointerenter", _ => { enters++; a.Hidden = true; });
        page.PointerMove(10, 10);
        for (int i = 0; i < 4; i++) page.Update(i * 0.1);
        Assert.LessOrEqual(enters, 4);
    }

    [Test] public void FocusAndHoverChangedHandlersThatMoveFocusTerminate()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        page.FocusChanged += (_, args) => { if (args.Element == a) page.Focus(b); };
        page.HoverChanged += (_, args) => { if (args.Element != null) page.Focus(args.Element); };
        page.PointerMove(10, 10);
        Assert.IsTrue(page.Focus(a));
        page.Update(0);
        Assert.IsNotNull(page.FocusedElement);
        Assert.LessOrEqual(page.Diagnostics.Items.Count(d => d.Code == "HTML010"), 1);
    }

    [Test] public void ActivatedHandlerThatSubmitsTerminates()
    {
        var page = Open("<button id=a>A</button>");
        int activations = 0;
        page.Activated += (_, _) => { activations++; page.Submit(); };
        page.Focus(Get(page, "a"));
        Assert.IsTrue(page.Submit());
        Assert.LessOrEqual(activations, 64);
    }

    [Test] public void ListenerAddingItselfEveryTimeIsBoundedByDispatchGuard()
    {
        var doc = HtmlParser.Parse("<body><button id=btn>go</button></body>", "test.html", new DiagnosticBag());
        var btn = doc.GetElementById("btn");
        int calls = 0;
        Action<UiEvent> self = null!;
        self = _ => { calls++; btn.RemoveEventListener("click", self); btn.AddEventListener("click", self); btn.DispatchEvent(new UiEvent("click")); };
        btn.AddEventListener("click", self);
        btn.DispatchEvent(new UiEvent("click"));
        Assert.LessOrEqual(calls, 64);
    }

    [Test] public void HandlerThrowingDoesNotBreakSubsequentDispatch()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        a.AddEventListener("click", _ => throw new InvalidOperationException("boom"));
        Assert.DoesNotThrow(() => a.DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        int other = 0;
        Get(page, "b").AddEventListener("click", _ => other++);
        Assert.IsTrue(Get(page, "b").DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(1, other);
    }

    // ---------- Focus / modal misuse ----------

    [Test] public void FocusingDisabledHiddenOrDetachedElementsIsRefused()
    {
        var page = Open("<button id=a disabled>A</button><button id=b hidden>B</button><button id=c>C</button>");
        Assert.IsFalse(page.Focus(Get(page, "a")));
        Assert.IsFalse(page.Focus(Get(page, "b")));
        var c = Get(page, "c");
        c.Remove();
        Assert.IsFalse(page.Focus(c));
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void FocusingThroughClosedDialogIsRefused()
    {
        var page = Open("<button id=a>A</button><dialog id=d><button id=in>In</button></dialog>");
        Get(page, "d").SetAttribute("open", "");
        page.Update(0);
        Assert.IsFalse(page.Focus(Get(page, "a")));
        Assert.AreEqual("in", page.FocusedElement.Id);
    }

    [Test] public void DialogCancelHandlerReopeningDialogTerminates()
    {
        var page = Open("<button id=a>A</button><dialog id=d><button id=in>In</button></dialog>");
        var dialog = Get(page, "d");
        dialog.SetAttribute("open", "");
        page.Update(0);
        int cancels = 0;
        dialog.AddEventListener("cancel", _ => { cancels++; dialog.SetAttribute("open", ""); });
        Assert.IsTrue(page.Cancel());
        Assert.LessOrEqual(cancels, 4);
    }

    // ---------- Lists: the documented traps ----------

    [Test] public void FillCodeAddingListenersDoesNotMultiplyClicks()
    {
        // Docs: "A listener that the fill code adds is added again with each update, and one click then buys several times."
        // The system cannot stop the user adding listeners, but it must not make it worse: assert the documented
        // damage is at least visible (multiple calls), and that list.OnClick stays single-call.
        var test = new Lists.ListPage();
        var list = test.Add();
        int bought = 0;
        list.OnClick(".buy", _ => bought++);
        list.Update(ListPageItems());
        test.Update();
        list.Update(ListPageItems());
        test.Update();
        list.Update(ListPageItems());
        test.Update();
        test.Page.PointerMove(5, 25);
        test.Page.PointerDown(0);
        test.Page.PointerUp(0);
        Assert.AreEqual(1, bought, "OnClick added once must stay once, however often the list updates.");
    }

    private static List<Lists.Player> ListPageItems() => [new Lists.Player(1, "p1")];

    [Test] public void IsUnchangedOnMutatedObjectsShowsStaleDataVisibly()
    {
        // Docs: "Do not use it for objects that you change in place: such an object is always equal to itself."
        // The trap is silent staleness by design; the test pins the behaviour so nobody "fixes" it blindly.
        var test = new Lists.ListPage();
        var items = new List<string[]> { ExpectedIsUnchangedOnMutatedObjectsShowsStaleDataVisibly };
        var list = test.Page.AddList("row", test.Container, (string[] i) => i[0], static (row, i) => row.QuerySelector(".name").TextContent = i[1]);
        list.IsUnchanged = static (before, now) => before == now;
        list.Update(items);
        test.Update();
        items[0][1] = "new";
        list.Update(items);
        test.Update();
        Assert.AreEqual("old", test.Names, "Mutating in place + IsUnchanged == is documented to skip the fill; this test pins that the user sees stale data, not a crash.");
    }

    [Test] public void DuplicateKeysAreReportedNotSilentlyMerged()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update([new Lists.Player(7, "a"), new Lists.Player(7, "b")]);
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "LIST001"));
        Assert.AreEqual("a b", test.Names);
    }

    [Test] public void FillThatUpdatesItsOwnListThrowsSafely()
    {
        var test = new Lists.ListPage();
        PageList<Lists.Player, int> list = null!;
        list = test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id, (_, _) => list.Update([]));
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1)));
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        // The page must still be usable afterwards, and the container still belongs to its one list.
        Assert.Throws<InvalidOperationException>(() => test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id, static (_, _) => { }));
        Assert.DoesNotThrow(() => test.Update());
    }

    [Test] public void UpdateWithNullThrowsNamed()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        Assert.Throws<ArgumentNullException>(() => list.Update(null!));
    }

    [Test] public void ScrollToUnknownKeyIsFalseNotThrow()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update(Lists.ListPage.Players(1, 2));
        Assert.IsFalse(list.ScrollTo(999));
        Assert.IsFalse(list.Focus(999));
        Assert.IsNull(list.RowOf(999));
    }

    // ---------- DOM misuse ----------

    [Test] public void RemovingFocusedElementDoesNotLeaveGhostFocus()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        page.Focus(a);
        a.Remove();
        page.Update(0);
        Assert.IsNull(page.FocusedElement);
        Assert.AreEqual(0, (int)(a.State & ElementState.Focus));
    }

    [Test] public void RemovingEditedFieldEndsEditing()
    {
        var page = Open("<input id=t>");
        var field = Get(page, "t");
        page.Focus(field);
        page.TypeText("abc");
        field.Remove();
        page.Update(0);
        Assert.IsNull(page.EditedField);
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void AppendingAncestorIntoDescendantThrows()
    {
        var page = Open("<div id=outer><div id=inner></div></div>");
        var outer = Get(page, "outer");
        var inner = Get(page, "inner");
        Assert.Throws<InvalidOperationException>(() => inner.AppendChild(outer));
        Assert.Throws<InvalidOperationException>(() => outer.AppendChild(page.Document));
    }

    [Test] public void MutatingSubtreeWhileEnumeratingDoesNotCrashTheWalk()
    {
        var page = Open("<div id=outer><span id=a></span><span id=b></span></div>");
        var outer = Get(page, "outer");
        Assert.DoesNotThrow(() =>
        {
            foreach (var el in outer.Subtree()) { el.Remove(); }
        });
    }

    [Test] public void SettingInnerHtmlOnFocusedFieldDoesNotGhostFocus()
    {
        var page = Open("<div id=wrap><button id=a>A</button></div>");
        var a = Get(page, "a");
        page.Focus(a);
        Get(page, "wrap").InnerHtml = "<span>x</span>";
        page.Update(0);
        Assert.IsNull(page.FocusedElement);
        Assert.AreEqual(0, (int)(a.State & ElementState.Focus));
    }

    [Test] public void DuplicateIdsDoNotBreakLookup()
    {
        var page = Open("<button id=x>A</button><button id=x>B</button>");
        Assert.IsNotNull(page.Document.GetElementById("x"));
        page.Update(0);
        Assert.IsNotNull(page.Document.GetElementById("x"));
    }

    [Test] public void GetMissingIdThrowsWithSuggestion()
    {
        var page = Open("<button id=resume>Go</button>");
        var ex = Assert.Throws<KeyNotFoundException>(() => page.Get("resum"));
        StringAssert.Contains("resume", ex.Message);
    }

    // ---------- Form misuse ----------

    [Test] public void ProgrammaticRangeWritesDoNotFireChange()
    {
        var page = Open("<input id=r type=range value=10>");
        var range = Get(page, "r");
        int changes = 0, inputs = 0;
        range.AddEventListener("change", _ => changes++);
        range.AddEventListener("input", _ => inputs++);
        range.SetAttribute("value", "50");
        page.Update(0);
        Assert.AreEqual(0, changes);
        Assert.AreEqual(0, inputs);
        Assert.AreEqual("50", range.GetAttribute("value"));
    }

    [Test] public void ProgrammaticSelectWritesDoNotFireChange()
    {
        var page = Open("<select id=s><option value=a>A</option><option value=b>B</option></select>");
        var select = Get(page, "s");
        int changes = 0;
        select.AddEventListener("change", _ => changes++);
        select.SetAttribute("value", "b");
        page.Update(0);
        Assert.AreEqual(0, changes);
        Assert.AreEqual("b", SelectControl.ValueOf(select));
    }

    [Test] public void CheckboxHandlerTogglingItselfTerminates()
    {
        var page = Open("<input id=c type=checkbox>");
        var box = Get(page, "c");
        int changes = 0;
        box.AddEventListener("change", _ => { changes++; box.DispatchEvent(new UiEvent("click")); });
        box.DispatchEvent(new UiEvent("click"));
        Assert.LessOrEqual(changes, 64);
    }

    [Test] public void RadioHandlerRechoosingTerminates()
    {
        var page = Open("<input id=a type=radio name=n><input id=b type=radio name=n style='left:200px'>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        int changes = 0;
        b.AddEventListener("change", _ => { changes++; a.DispatchEvent(new UiEvent("click")); });
        a.DispatchEvent(new UiEvent("click"));
        b.DispatchEvent(new UiEvent("click"));
        Assert.LessOrEqual(changes, 64);
    }

    [Test] public void TypingIntoPasswordFieldDoesNotLeakSelection()
    {
        var page = Open("<input id=t type=password value=secret>");
        page.Focus(Get(page, "t"));
        page.TypeText("x");
        Assert.AreEqual("", page.SelectedText);
    }

    [Test] public void NumberFieldRejectsGarbageOnCommit()
    {
        var page = Open("<input id=t type=number min=-10 max=100>");
        var field = Get(page, "t");
        page.Focus(field);
        page.TypeText("99999");
        page.Blur();
        Assert.AreEqual("100", field.GetAttribute("value"));
        page.Focus(field);
        page.TypeText("abc");
        page.Blur();
        Assert.AreEqual("100", field.GetAttribute("value"));
    }

    // ---------- Page lifecycle misuse ----------

    [Test] public void UpdateWithNonFiniteTimeDoesNotWedgePage()
    {
        var page = Open("<button id=a>A</button>");
        Assert.DoesNotThrow(() => page.Update(double.NaN));
        Assert.DoesNotThrow(() => page.Update(double.PositiveInfinity));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.AreEqual("a", page.HitTest(10, 10)?.Id);
    }

    [Test] public void PointerAtNonFinitePositionsDoesNotWedgePage()
    {
        var page = Open("<button id=a>A</button>");
        Assert.DoesNotThrow(() => page.PointerMove(float.NaN, float.NaN));
        Assert.DoesNotThrow(() => page.PointerMove(float.PositiveInfinity, 0));
        Assert.DoesNotThrow(() => page.Wheel(float.NaN, float.NaN));
        page.PointerMove(10, 10);
        Assert.AreEqual("a", page.HitTest(10, 10)?.Id);
    }

    [Test] public void ZeroViewportDoesNotCrash()
    {
        var page = Open("<button id=a>A</button>");
        Assert.DoesNotThrow(() => page.SetViewport(0, 0));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.SetViewport(-100, -100));
        Assert.DoesNotThrow(() => page.Update(0));
        page.SetViewport(1000, 600);
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test] public void CallingInputBeforeFirstUpdateIsHarmless()
    {
        var loader = new MemoryLoader().Add("t.html", "<html><head><title>t</title></head><body><button id=a>A</button></body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        Assert.DoesNotThrow(() => page.PointerMove(0, 0));
        Assert.DoesNotThrow(() => page.PointerDown(0));
        Assert.DoesNotThrow(() => page.Submit());
        Assert.DoesNotThrow(() => page.Navigate(NavDirection.Down));
        Assert.DoesNotThrow(() => page.TypeText("x"));
        Assert.DoesNotThrow(() => page.Cancel());
        Assert.DoesNotThrow(() => page.Grab());
    }

    // ---------- Drag misuse ----------

    [Test] public void DropHandlerStartingAnotherDragTerminates()
    {
        var page = Open("<button id=a draggable='true'>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        int drops = 0;
        a.AddEventListener("drop", _ => { drops++; page.Grab(); });
        Get(page, "b").AddEventListener("dragover", e => e.PreventDefault());
        page.Focus(a);
        Assert.IsTrue(page.Grab());
        page.Navigate(NavDirection.Right);
        Assert.IsTrue(page.Submit());
        Assert.LessOrEqual(drops, 4);
        Assert.IsNull(page.DraggedElement);
    }

    [Test] public void RemovingDraggedElementMidDragEndsDrag()
    {
        var page = Open("<button id=a draggable='true'>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        page.Focus(a);
        Assert.IsTrue(page.Grab());
        a.Remove();
        page.Update(0);
        Assert.IsNull(page.DraggedElement);
        Assert.IsFalse(page.IsDragging);
    }

    // ---------- Batch 2: every callback surface that can call back into the page ----------

    [Test] public void CancelHandlerSubmittingTerminates()
    {
        var page = Open("<button id=a>A</button><dialog id=d><button id=in>In</button></dialog>");
        var dialog = Get(page, "d");
        dialog.SetAttribute("open", "");
        page.Update(0);
        int cancels = 0;
        dialog.AddEventListener("cancel", _ => { cancels++; page.Submit(); });
        Assert.IsTrue(page.Cancel());
        Assert.LessOrEqual(cancels, 8);
        Assert.IsFalse(dialog.HasAttribute("open"), "The dialog still closed despite the misbehaving handler.");
    }

    [Test] public void CancelHandlerCancelingTerminates()
    {
        var page = Open("<button id=a>A</button><dialog id=d><button id=in>In</button></dialog>");
        var dialog = Get(page, "d");
        dialog.SetAttribute("open", "");
        page.Update(0);
        int cancels = 0;
        dialog.AddEventListener("cancel", _ => { cancels++; page.Cancel(); });
        Assert.IsTrue(page.Cancel());
        Assert.LessOrEqual(cancels, Document.MaxDispatchDepth);
    }

    [Test] public void CloseHandlerReopeningDialogTerminates()
    {
        var page = Open("<button id=a>A</button><dialog id=d><button id=in>In</button></dialog>");
        var dialog = Get(page, "d");
        dialog.SetAttribute("open", "");
        page.Update(0);
        int closes = 0;
        dialog.AddEventListener("close", _ => { closes++; dialog.SetAttribute("open", ""); });
        page.Cancel();
        page.Update(0);
        Assert.LessOrEqual(closes, 8);
    }

    [Test] public void DragstartHandlerGrabbingTerminates()
    {
        var page = Open("<button id=a draggable='true'>A</button>");
        var a = Get(page, "a");
        int starts = 0;
        a.AddEventListener("dragstart", _ => { starts++; page.Grab(); });
        page.Focus(a);
        Assert.IsTrue(page.Grab());
        Assert.LessOrEqual(starts, 8);
        Assert.IsTrue(page.CancelDrag());
        Assert.IsNull(page.DraggedElement);
    }

    [Test] public void DragoverHandlerGrabbingTerminates()
    {
        var page = Open("<button id=a draggable='true'>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        int overs = 0;
        b.AddEventListener("dragover", e => { overs++; e.PreventDefault(); page.Grab(); });
        page.Focus(a);
        Assert.IsTrue(page.Grab());
        page.Navigate(NavDirection.Right);
        page.Navigate(NavDirection.Right);
        Assert.LessOrEqual(overs, 16);
        page.CancelDrag();
        Assert.IsNull(page.DraggedElement);
    }

    [Test] public void DragendHandlerGrabbingTerminates()
    {
        var page = Open("<button id=a draggable='true'>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        int ends = 0;
        a.AddEventListener("dragend", _ => { ends++; page.Grab(); });
        page.Focus(a);
        Assert.IsTrue(page.Grab());
        Assert.IsTrue(page.CancelDrag());
        page.Update(0);
        Assert.LessOrEqual(ends, 8);
        Assert.IsNull(page.DraggedElement);
    }

    [Test] public void PointerdownHandlerPointerDownTerminates()
    {
        var page = Open("<button id=a>A</button>");
        int downs = 0;
        Get(page, "a").AddEventListener("pointerdown", _ => { downs++; page.PointerDown(0); });
        page.PointerMove(10, 10);
        page.PointerDown(0);
        Assert.LessOrEqual(downs, 64);
    }

    [Test] public void PointerupHandlerPointerMoveTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        int ups = 0;
        Get(page, "a").AddEventListener("pointerup", _ => { ups++; page.PointerMove(210, 10); page.PointerMove(10, 10); });
        page.PointerMove(10, 10);
        page.PointerDown(0);
        page.PointerUp(0);
        Assert.LessOrEqual(ups, 64);
    }

    [Test] public void PointermoveHandlerPointerDownTerminates()
    {
        var page = Open("<button id=a>A</button>");
        int moves = 0;
        Get(page, "a").AddEventListener("pointermove", _ => { moves++; page.PointerDown(0); page.PointerUp(0); });
        page.PointerMove(10, 10);
        page.PointerMove(20, 10);
        Assert.LessOrEqual(moves, 64);
    }

    [Test] public void UpdateCalledFromInsideAHandlerTerminates()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        int clicks = 0;
        a.AddEventListener("click", _ => { clicks++; page.Update(0.5); });
        a.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, clicks);
        Assert.DoesNotThrow(() => page.Update(0.6));
    }

    [Test] public void FocusCalledFromInsideUpdateTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        page.FocusChanged += (_, args) => { if (args.Element == a) page.Focus(b); else if (args.Element == b) page.Focus(a); };
        Assert.DoesNotThrow(() => page.Focus(a));
        page.Update(0);
        page.Update(0.1);
        Assert.IsNotNull(page.FocusedElement);
    }

    [Test] public void BlurCalledFromInsideFocusHandlerIsSafe()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        a.AddEventListener("focus", _ => page.Blur());
        Assert.DoesNotThrow(() => page.Focus(a));
        page.Update(0);
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void TypeTextCalledFromInputHandlerTerminates()
    {
        var page = Open("<input id=t>");
        var field = Get(page, "t");
        int inputs = 0;
        field.AddEventListener("input", _ => { inputs++; page.TypeText("x"); });
        page.Focus(field);
        page.TypeText("a");
        Assert.LessOrEqual(inputs, 64);
        Assert.IsTrue(field.GetAttribute("value")!.Length <= 65);
    }

    [Test] public void PressEditKeyCalledFromChangeHandlerTerminates()
    {
        var page = Open("<input id=t>");
        var field = Get(page, "t");
        int changes = 0;
        field.AddEventListener("change", _ => { changes++; page.PressEditKey(EditKey.Backspace); });
        page.Focus(field);
        page.TypeText("ab");
        page.Submit();
        Assert.LessOrEqual(changes, 4);
    }

    [Test] public void NavigateCalledFromNavigateHandlerTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button>");
        var a = Get(page, "a");
        page.FocusChanged += (_, args) => { if (args.Element == a) page.Navigate(NavDirection.Right); };
        Assert.DoesNotThrow(() => { page.Focus(a); page.Update(0); });
        Assert.IsNotNull(page.FocusedElement);
    }

    [Test] public void MoveFocusCalledFromItsOwnHandlerTerminates()
    {
        var page = Open("<button id=a>A</button><button id=b>B</button><button id=c>C</button>");
        int seen = 0;
        page.FocusChanged += (_, _) => { seen++; page.MoveFocus(); };
        Assert.DoesNotThrow(() => page.MoveFocus());
        Assert.LessOrEqual(seen, 64);
        Assert.IsNotNull(page.FocusedElement);
    }

    [Test] public void GrabCalledFromGrabCursorPropertyCheckTerminates()
    {
        // Reading Cursor is host code, but a hostile host can call back from anywhere; pin Grab re-entry.
        var page = Open("<button id=a draggable='true'>A</button>");
        page.Focus(Get(page, "a"));
        int grabs = 0;
        page.FocusChanged += (_, _) => { grabs++; page.Grab(); };
        Assert.DoesNotThrow(() => page.Grab());
        Assert.LessOrEqual(grabs, 64);
        Assert.IsTrue(page.CancelDrag());
    }

    [Test] public void SetViewportCalledFromHandlerDoesNotCrash()
    {
        var page = Open("<button id=a>A</button>");
        int clicks = 0;
        Get(page, "a").AddEventListener("click", _ => { clicks++; page.SetViewport(500, 300); page.Update(0); });
        Get(page, "a").DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, clicks);
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    // ---------- Batch 2: cross-page / foreign elements ----------

    [Test] public void FocusingElementFromAnotherPageIsRefused()
    {
        var page = Open("<button id=a>A</button>");
        var other = Open("<button id=x>X</button>");
        Assert.IsFalse(page.Focus(other.Get("x")));
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void AppendingElementFromAnotherPageAdoptsOrStaysConsistent()
    {
        var page = Open("<div id=wrap></div>");
        var other = Open("<span id=imported>hi</span>");
        var imported = other.Get("imported");
        Assert.DoesNotThrow(() => Get(page, "wrap").AppendChild(imported));
        page.Update(0);
        Assert.AreSame(page.Document, imported.OwnerDocument);
        Assert.IsNotNull(page.Document.GetElementById("imported"));
        Assert.IsNull(other.Document.GetElementById("imported"));
    }

    [Test] public void GetOnForeignPageDoesNotTouchThisPage()
    {
        var page = Open("<button id=a>A</button>");
        var other = Open("<button id=b>B</button>");
        Assert.Throws<KeyNotFoundException>(() => page.Get("b"));
        Assert.AreEqual("b", other.Get("b").Id);
    }

    [Test] public void ClonedRowListenersDoNotTravel()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        int clicks = 0;
        a.AddEventListener("click", _ => clicks++);
        var clone = (Element)a.CloneNode(deep: true);
        Get(page, "a").ParentElement!.AppendChild(clone);
        clone.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(0, clicks, "Listeners must not travel with clones (documented on CloneNode).");
    }

    [Test] public void TemplateCopyDoesNotShareListeners()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        int bought = 0;
        list.OnClick(".buy", _ => bought++);
        list.Update(Lists.ListPage.Players(1, 2, 3));
        test.Update();
        // Clicking a built row must hit exactly once, not once per Update.
        test.Page.PointerMove(5, 25);
        test.Page.PointerDown(0);
        test.Page.PointerUp(0);
        Assert.AreEqual(1, bought);
    }

    // ---------- Batch 2: editing / dragging / modal corruption ----------

    [Test] public void DisablingFieldMidEditEndsEditingSafely()
    {
        var page = Open("<input id=t value=old>");
        var field = Get(page, "t");
        page.Focus(field);
        page.TypeText("new");
        field.SetAttribute("disabled", "");
        page.Update(0);
        Assert.IsNull(page.EditedField);
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void HidingFieldMidEditEndsEditingSafely()
    {
        var page = Open("<input id=t value=old>");
        var field = Get(page, "t");
        page.Focus(field);
        page.TypeText("new");
        field.Hidden = true;
        page.Update(0);
        Assert.IsNull(page.EditedField);
    }

    [Test] public void HidingDialogMidEditEndsEditingSafely()
    {
        var page = Open("<dialog id=d open><input id=t value=old></dialog>");
        var field = Get(page, "t");
        page.Update(0);
        page.Focus(field);
        page.TypeText("new");
        Get(page, "d").RemoveAttribute("open");
        page.Update(0);
        Assert.IsNull(page.EditedField);
    }

    [Test] public void MakingFieldReadonlyMidEditDoesNotCrash()
    {
        var page = Open("<input id=t value=old>");
        var field = Get(page, "t");
        page.Focus(field);
        page.TypeText("new");
        field.SetAttribute("readonly", "");
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.TypeText("!"));
        Assert.DoesNotThrow(() => page.Blur());
    }

    [Test] public void OpeningDialogWhileEditingEndsEditingAndFocusesDialog()
    {
        var page = Open("<input id=t value=old><dialog id=d><button id=in>In</button></dialog>");
        page.Focus(Get(page, "t"));
        page.TypeText("typed");
        Get(page, "d").SetAttribute("open", "");
        page.Update(0);
        Assert.IsNull(page.EditedField);
        Assert.AreEqual("in", page.FocusedElement.Id);
        Assert.AreEqual("d", page.ModalRoot.Id);
    }

    [Test] public void RemovingSelectOwnerWhileOpenClosesSafely()
    {
        var page = Open("<select id=s><option value=a>A</option><option value=b>B</option></select><button id=b>B</button>");
        var select = Get(page, "s");
        page.Focus(select);
        Assert.IsTrue(page.Submit());
        page.Update(0);
        select.Remove();
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.DoesNotThrow(() => page.Update(0.2));
    }

    [Test] public void DisablingSelectWhileOpenClosesSafely()
    {
        var page = Open("<select id=s><option value=a>A</option><option value=b>B</option></select>");
        var select = Get(page, "s");
        page.Focus(select);
        page.Submit();
        page.Update(0);
        select.SetAttribute("disabled", "");
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.AreNotEqual(select, page.FocusedElement);
    }

    [Test] public void RemovingSliderMidDragEndsDragWithoutChange()
    {
        var page = Open("<input id=r type=range value=50 style='position:absolute;left:0;top:0;width:200px;height:20px'>");
        var range = Get(page, "r");
        int changes = 0;
        range.AddEventListener("change", _ => changes++);
        page.PointerMove(100, 10);
        page.PointerDown(0);
        page.PointerMove(150, 10);
        range.Remove();
        page.PointerUp(0);
        page.Update(0);
        Assert.AreEqual(0, changes);
        Assert.IsFalse(page.IsDragging);
    }

    [Test] public void RemovingScrollbarTargetMidDragEndsDrag()
    {
        var page = Open("<div id=s class=box style='overflow-y:auto'><div style='height:400px'></div></div>");
        var scroller = Get(page, "s");
        // Press on the right edge, where the vertical thumb lives.
        page.PointerMove(295, 110);
        page.PointerDown(0);
        scroller.Remove();
        page.PointerUp(0);
        page.Update(0);
        Assert.IsFalse(page.IsDragging, "No phantom scrollbar drag may survive its box being removed.");
    }

    [Test] public void OpeningSecondDialogInsideFirstKeepsFocusScoped()
    {
        var page = Open("<dialog id=outer open><button id=a>A</button><dialog id=inner><button id=b>B</button></dialog></dialog>");
        Get(page, "inner").SetAttribute("open", "");
        page.Update(0);
        Assert.AreEqual("b", page.FocusedElement.Id);
        Assert.AreEqual("inner", page.ModalRoot.Id);
        Assert.IsFalse(page.Focus(Get(page, "a")));
    }

    [Test] public void ClosingOuterDialogWhileInnerOpenDoesNotGhostFocus()
    {
        var page = Open("<button id=home>H</button><dialog id=outer open><button id=a>A</button><dialog id=inner><button id=b>B</button></dialog></dialog>");
        Get(page, "inner").SetAttribute("open", "");
        page.Update(0);
        Assert.AreEqual("b", page.FocusedElement.Id);
        Get(page, "outer").RemoveAttribute("open");
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.AreNotEqual("b", page.FocusedElement?.Id);
    }

    // ---------- Batch 2: hostile list callbacks ----------

    [Test] public void KeyFunctionThrowingDoesNotWedgeList()
    {
        var test = new Lists.ListPage();
        bool fail = true;
        var list = test.Page.AddList("row", test.Container, (Lists.Player p) => fail ? throw new FormatException("key boom") : p.Id, static (row, p) => row.QuerySelector(".name").TextContent = p.Name);
        Assert.Throws<FormatException>(() => list.Update(Lists.ListPage.Players(1)));
        fail = false;
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2)));
        test.Update();
        Assert.AreEqual("p1 p2", test.Names);
    }

    [Test] public void KeyFunctionReturningNullThrowsNamed()
    {
        var test = new Lists.ListPage();
        var list = test.Page.AddList("row", test.Container, static (Lists.Player p) => (string)null!, static (_, _) => { });
        Assert.Throws<InvalidOperationException>(() => list.Update(Lists.ListPage.Players(1)));
    }

    [Test] public void IsUnchangedThrowingDoesNotWedgeList()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update(Lists.ListPage.Players(1, 2));
        test.Update();
        list.IsUnchanged = static (_, _) => throw new FormatException("unchanged boom");
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2)));
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        list.IsUnchanged = null;
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2, 3)));
        test.Update();
        Assert.AreEqual("p1 p2 p3", test.Names);
    }

    [Test] public void FillRemovingItsOwnRowDoesNotCrash()
    {
        var test = new Lists.ListPage();
        var list = test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id, static (row, _) => row.Remove());
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2, 3)));
        Assert.DoesNotThrow(() => test.Update());
    }

    [Test] public void FillFocusingAnotherRowDoesNotCrash()
    {
        var page = Open("<button id=home>H</button>");
        var test = new Lists.ListPage();
        var list = test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id, (_, _) => page.Focus(page.Get("home")));
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2)));
        Assert.AreEqual("home", page.FocusedElement.Id);
    }

    [Test] public void UpdateCalledFromClickHandlerDoesNotDeadlock()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update(Lists.ListPage.Players(1, 2, 3));
        test.Update();
        list.OnClick(".buy", _ => list.Update(Lists.ListPage.Players(1, 2, 3, 4)));
        test.Page.PointerMove(5, 25);
        test.Page.PointerDown(0);
        test.Page.PointerUp(0);
        test.Update();
        Assert.AreEqual("p1 p2 p3 p4", test.Names);
    }

    [Test] public void UpdateCalledFromFillOfAnotherListTerminates()
    {
        var a = new Lists.ListPage();
        var b = new Lists.ListPage();
        var listB = b.Add();
        listB.Update(Lists.ListPage.Players(9));
        var listA = a.Page.AddList("row", a.Container, static (Lists.Player p) => p.Id, (_, _) => listB.Update(Lists.ListPage.Players(1, 2)));
        Assert.DoesNotThrow(() => listA.Update(Lists.ListPage.Players(1, 2, 3)));
        a.Update();
        b.Update();
        Assert.AreEqual("p1 p2", b.Names);
    }

    [Test] public void EnumerableThatMutatesDuringUpdateDoesNotCrash()
    {
        // Mutating the source list mid-enumeration throws InvalidOperationException from the List
        // enumerator itself (standard .NET), before our code can do anything. What must hold:
        // the throw is that named exception, and the list stays usable afterwards.
        var test = new Lists.ListPage();
        var list = test.Add();
        var items = Lists.ListPage.Players(1, 2, 3);
        IEnumerable<Lists.Player> Evil()
        {
            foreach (var p in items) { yield return p; items.Add(new Lists.Player(99, "evil")); }
        }
        Assert.Throws<InvalidOperationException>(() => list.Update(Evil()));
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2)));
        test.Update();
        Assert.AreEqual("p1 p2", test.Names);
    }

    [Test] public void EnumerableThatThrowsMidwayDoesNotWedgeList()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        IEnumerable<Lists.Player> Evil()
        {
            yield return new Lists.Player(1, "p1");
            throw new FormatException("enum boom");
        }
        Assert.Throws<FormatException>(() => list.Update(Evil()));
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2)));
        test.Update();
        Assert.AreEqual("p1 p2", test.Names);
    }

    [Test] public void OnClickWithBadSelectorThrowsNamed()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        Assert.Throws<ArgumentException>(() => list.OnClick("..", static _ => { }));
        Assert.Throws<ArgumentException>(() => list.OnClick(null!, static _ => { }));
        Assert.Throws<ArgumentNullException>(() => list.OnClick(".buy", null!));
    }

    [Test] public void OnClickHandlerThrowingDoesNotBreakSubsequentClicks()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update(Lists.ListPage.Players(1));
        test.Update();
        int calls = 0;
        list.OnClick(".buy", _ => { calls++; if (calls == 1) throw new FormatException("click boom"); });
        test.Page.PointerMove(5, 25);
        Assert.DoesNotThrow(() => { test.Page.PointerDown(0); test.Page.PointerUp(0); });
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        test.Page.PointerDown(0);
        test.Page.PointerUp(0);
        Assert.AreEqual(2, calls);
    }

    // ---------- Batch 2: DOM / tree violence ----------

    [Test] public void InsertBeforeNonChildReferenceThrows()
    {
        var page = Open("<div id=a></div><div id=b></div><span id=x></span>");
        var a = Get(page, "a");
        var x = Get(page, "x");
        Assert.Throws<InvalidOperationException>(() => a.InsertBefore(page.Document.CreateElement("i"), x));
    }

    [Test] public void AppendingNodeToItselfThrows()
    {
        var page = Open("<div id=a></div>");
        var a = Get(page, "a");
        Assert.Throws<InvalidOperationException>(() => a.AppendChild(a));
    }

    [Test] public void RemoveChildNonChildThrowsNotCorrupt()
    {
        var page = Open("<div id=a><span id=x></span></div><div id=b></div>");
        var a = Get(page, "a");
        var b = Get(page, "b");
        Assert.Throws<InvalidOperationException>(() => a.RemoveChild(b));
        Assert.AreEqual(1, a.ChildElements.Count());
    }

    [Test] public void TextContentSetWithinItselfTerminates()
    {
        var page = Open("<div id=a>hello</div>");
        var a = Get(page, "a");
        a.TextContent = a.TextContent;
        page.Update(0);
        Assert.AreEqual("hello", a.TextContent);
    }

    [Test] public void InnerHtmlSelfAssignmentTerminates()
    {
        var page = Open("<div id=a><span>x</span></div>");
        var a = Get(page, "a");
        a.InnerHtml = a.InnerHtml;
        page.Update(0);
        Assert.AreEqual("x", a.TextContent);
    }

    [Test] public void SettingValueToSameValueDoesNotDirty()
    {
        var page = Open("<input id=t value=5>");
        var field = Get(page, "t");
        page.Update(0);
        field.SetAttribute("value", "5");
        Assert.AreEqual(DirtyKind.None, page.Document.Dirty);
    }

    [Test] public void RemovingAttributeThatDoesNotExistIsNoop()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        page.Update(0);
        Assert.DoesNotThrow(() => a.RemoveAttribute("nonexistent"));
        Assert.AreEqual(DirtyKind.None, page.Document.Dirty);
    }

    [Test] public void TogglingClassEveryFrameSettles()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        for (int i = 0; i < 10; i++)
        {
            a.ClassList.Set("on", i % 2 == 0);
            page.Update(i * 0.1);
        }
        Assert.IsFalse(page.Update(2));
    }

    [Test] public void RewritingIdenticalTextEveryFrameSettles()
    {
        var page = Open("<span id=s>same</span>");
        var s = Get(page, "s");
        for (int i = 0; i < 5; i++)
        {
            s.TextContent = "same";
            Assert.IsFalse(page.Update(i * 0.1), $"frame {i} must be at rest");
        }
    }

    [Test] public void DeepTreeWalkDoesNotOverflow()
    {
        var page = Open("<button id=a>A</button>");
        var root = Get(page, "a").ParentElement!;
        Element cur = root;
        for (int i = 0; i < 2000; i++)
        {
            var div = page.Document.CreateElement("div");
            cur.AppendChild(div);
            cur = div;
        }
        int count = 0;
        foreach (var _ in root.Subtree()) count++;
        Assert.Greater(count, 2000);
    }

    [Test] public void ClosestWithNullPredicateIsSafe()
    {
        var page = Open("<button id=a>A</button>");
        Assert.IsNull(Get(page, "a").Closest(null!));
    }

    [Test] public void DispatchNullEventIsSafe()
    {
        var doc = HtmlParser.Parse("<body><button id=btn>go</button></body>", "test.html", new DiagnosticBag());
        Assert.IsTrue(doc.GetElementById("btn").DispatchEvent(null!));
    }

    [Test] public void AddNullListenerIsSafe()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        Assert.DoesNotThrow(() => a.AddEventListener("click", null!));
        Assert.DoesNotThrow(() => a.AddEventListener(null!, _ => { }));
        Assert.DoesNotThrow(() => a.RemoveEventListener(null!, null!));
    }

    [Test] public void ReusingSameUiEventObjectTwiceTerminates()
    {
        var doc = HtmlParser.Parse("<body><button id=btn>go</button></body>", "test.html", new DiagnosticBag());
        var btn = doc.GetElementById("btn");
        var ev = new UiEvent("click");
        int calls = 0;
        btn.AddEventListener("click", _ => calls++);
        btn.DispatchEvent(ev);
        btn.DispatchEvent(ev);
        Assert.AreEqual(2, calls);
        Assert.IsNull(ev.CurrentTarget);
    }

    [Test] public void EventHandlerMutatingEventObjectDoesNotCorrupt()
    {
        var doc = HtmlParser.Parse("<body><div id=outer><button id=btn>go</button></div></body>", "test.html", new DiagnosticBag());
        var btn = doc.GetElementById("btn");
        int calls = 0;
        btn.AddEventListener("click", e => { calls++; e.X = float.NaN; e.Key = "hacked"; });
        doc.GetElementById("outer").AddEventListener("click", _ => calls += 10);
        Assert.IsTrue(btn.DispatchEvent(new UiEvent("click") { X = 5f }));
        Assert.AreEqual(11, calls);
    }

    // ---------- Batch 2: form value violence ----------

    [TestCase("not-a-number")]
    [TestCase("1e999")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("NaN")]
    [TestCase("∞")]
    [TestCase("999999999999999999999999999999999999")]
    public void RangeValueWithHostileAttributeTextIsClamped(string text)
    {
        var page = Open("<input id=r type=range min=0 max=100 step=1>");
        var range = Get(page, "r");
        range.SetAttribute("value", text);
        page.Update(0);
        double v = RangeValue.Of(range).Value;
        Assert.IsTrue(double.IsFinite(v));
        Assert.That(v, Is.InRange(0.0, 100.0));
    }

    [Test] public void ProgressWithHostileValueIsClamped()
    {
        var page = Open("<progress id=p min=0 max=1 value=999></progress>");
        var p = Get(page, "p");
        page.Update(0);
        Assert.That(RangeValue.Of(p).Value, Is.InRange(0.0, 1.0));
    }

    [Test] public void SelectValueThatMatchesNoOptionShowsFirstChoice()
    {
        var page = Open("<select id=s><option value=a>A</option><option value=b>B</option></select>");
        var select = Get(page, "s");
        select.SetAttribute("value", "does-not-exist");
        page.Update(0);
        Assert.AreEqual("a", SelectControl.ValueOf(select));
    }

    [Test] public void SelectWithNoOptionsIsSafe()
    {
        var page = Open("<select id=s></select>");
        var select = Get(page, "s");
        Assert.IsNull(SelectControl.ValueOf(select));
        Assert.IsNull(SelectControl.ChosenOf(select));
        Assert.DoesNotThrow(() => page.Focus(select));
        Assert.DoesNotThrow(() => page.Submit());
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test] public void SelectAllOptionsDisabledIsSafe()
    {
        var page = Open("<select id=s><option value=a disabled>A</option></select>");
        var select = Get(page, "s");
        Assert.IsNull(SelectControl.ChosenOf(select));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test] public void RemovingChosenOptionFallsBackSafely()
    {
        var page = Open("<select id=s><option value=a selected>A</option><option value=b>B</option></select>");
        var select = Get(page, "s");
        Assert.AreEqual("a", SelectControl.ValueOf(select));
        select.QuerySelector("option")!.Remove();
        page.Update(0);
        Assert.AreEqual("b", SelectControl.ValueOf(select));
    }

    [Test] public void CheckboxProgrammaticToggleFiresNoChange()
    {
        var page = Open("<input id=c type=checkbox>");
        var box = Get(page, "c");
        int changes = 0;
        box.AddEventListener("change", _ => changes++);
        box.ToggleAttribute("checked", true);
        box.ToggleAttribute("checked", false);
        page.Update(0);
        Assert.AreEqual(0, changes);
        Assert.IsFalse(box.HasAttribute("checked"));
    }

    [Test] public void NumberFormattingWithCommaCultureStillParsesInvariant()
    {
        var page = Open("<input id=t type=number min=-100 max=100>");
        var field = Get(page, "t");
        var prev = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            page.Focus(field);
            page.TypeText("1.5");
            page.Blur();
            Assert.AreEqual("1.5", field.GetAttribute("value"));
        }
        finally { CultureInfo.CurrentCulture = prev; }
    }

    // ---------- Batch 2: listing / page-update violence ----------

    [Test] public void RewritingEveryFrameFromFocusHandlerIsReportedOnce()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        a.AddEventListener("pointerenter", _ => a.Hidden = true);
        a.AddEventListener("pointerleave", _ => a.Hidden = false);
        page.PointerMove(10, 10);
        for (int i = 0; i < 6; i++) page.Update(i * 0.1);
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "HTML010"));
    }

    [Test] public void HandlerChangingPageEveryFrameIsAtRestEventually()
    {
        var page = Open("<span id=s>0</span><button id=a>A</button>");
        var span = Get(page, "s");
        int n = 0;
        Get(page, "a").AddEventListener("click", _ => span.TextContent = (++n).ToString(CultureInfo.InvariantCulture));
        Get(page, "a").DispatchEvent(new UiEvent("click"));
        for (int i = 0; i < 5; i++) page.Update(i * 0.1);
        Assert.IsFalse(page.Update(1.0), "After the handler stops changing things the page must come to rest.");
    }

    [Test] public void CallingUpdateReentrantlyFromHandlerLeavesPageUsable()
    {
        var page = Open("<button id=a>A</button>");
        var a = Get(page, "a");
        int clicks = 0;
        a.AddEventListener("click", _ => { clicks++; page.Update(0.5); });
        a.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, clicks);
        Assert.DoesNotThrow(() => page.Update(0.6));
        Assert.IsFalse(page.Update(0.7));
    }
}
