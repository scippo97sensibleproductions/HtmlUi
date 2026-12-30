using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>Hover, press and click rules driven by a fake hit test.</summary>
[TestFixture]
internal class PointerControllerTests
{
    private Document doc;
    private Element root, panel, a, b, spanA, spanB, btn, btnSpan, other, disabledBtn, tabDiv, tabSpan, plain, plainSpan, deep, htmlEl, bodyEl;
    /// <summary>Event log lines in firing order.</summary>
    private readonly List<string> log = new();
    /// <summary>Elements that received a click, in order.</summary>
    private readonly List<Element> clicks = new();
    private PointerController c;

    /// <summary>By id.</summary>
    private static Element ById(Document d, string id)
    {
        foreach (var e in d.AllElements()) if (e.Id == id) return e;
        return null;
    }

    /// <summary>Page.</summary>
    private static Document Page()
    {
        return HtmlParser.Parse(
            "<html><body><div id=root>" +
            "<div id=panel><div id=a><span id=spanA>x</span></div><div id=b><span id=spanB>y</span></div></div>" +
            "<button id=btn><span id=btnSpan>go</span></button>" +
            "<button id=other>o</button>" +
            "<button id=disabledBtn disabled>d</button>" +
            "<div id=tabDiv tabindex=0><span id=tabSpan>t</span></div>" +
            "<div id=plain><span id=plainSpan>p</span></div>" +
            "<div id=deep><div><div><span id=deepSpan>z</span></div></div></div>" +
            "</div></body></html>", "t.html", new DiagnosticBag());
    }

    /// <summary>Hit.</summary>
    private Element Hit(float x, float y)
    {
        if (x < 0 || y < 0) return null;
        if (x < 10 && y < 10) return spanA;
        if (x < 20 && y < 10) return a;
        if (x < 40 && y < 10) return spanB;
        if (x < 50 && y < 10) return b;
        if (x < 100 && y < 100) return panel;
        if (x >= 200 && x < 260 && y >= 20 && y < 60) return btnSpan;
        if (x >= 200 && x < 300 && y >= 20 && y < 80) return btn;
        if (x >= 300 && x < 360 && y >= 20 && y < 60) return other;
        if (x >= 400 && x < 460 && y >= 20 && y < 60) return tabSpan;
        if (x >= 400 && x < 500 && y >= 20 && y < 80) return tabDiv;
        if (x >= 500 && x < 580 && y >= 20 && y < 60) return plainSpan;
        if (x >= 500 && x < 600 && y >= 20 && y < 80) return plain;
        if (x >= 600 && x < 700 && y >= 20 && y < 80) return deep;
        if (x >= 700 && x < 900 && y >= 20 && y < 80) return disabledBtn;
        return root;
    }

    /// <summary>Wire.</summary>
    private void Wire(Element e)
    {
        e.AddEventListener("pointerenter", ev => log.Add("enter:" + Name(e)));
        e.AddEventListener("pointerleave", ev => log.Add("leave:" + Name(e)));
        e.AddEventListener("pointerdown", ev => log.Add("down:" + Name(e) + "@" + ev.X + "," + ev.Y + "/b" + ev.Button));
        e.AddEventListener("pointerup", ev => log.Add("up:" + Name(e) + "@" + ev.X + "," + ev.Y + "/b" + ev.Button));
    }

    private static string Name(Element e) => string.IsNullOrEmpty(e.Id) ? e.TagName : e.Id;
    /// <summary>Has hov.</summary>
    private static bool HasHov(Element e) => e.State.HasFlag(ElementState.Hover);
    /// <summary>Has act.</summary>
    private static bool HasAct(Element e) => e.State.HasFlag(ElementState.Active);

    /// <summary>Assert chain hover.</summary>
    private void AssertChainHover(Element leaf)
    {
        var set = new HashSet<Element>();
        for (var e = leaf; e != null; e = e.ParentElement) set.Add(e);
        foreach (var e in new[] { htmlEl, bodyEl, root, panel, a, b, spanA, spanB, btn, btnSpan, other, disabledBtn, tabDiv, tabSpan, plain, plainSpan, deep })
            Assert.AreEqual(set.Contains(e), HasHov(e), "Hover on " + Name(e));
    }

    /// <summary>Builds the page fixture for the test.</summary>
    [SetUp]
    public void Setup()
    {
        doc = Page();
        htmlEl = doc.Root; bodyEl = doc.Body;
        root = ById(doc, "root"); panel = ById(doc, "panel"); a = ById(doc, "a"); b = ById(doc, "b");
        spanA = ById(doc, "spanA"); spanB = ById(doc, "spanB");
        btn = ById(doc, "btn"); btnSpan = ById(doc, "btnSpan"); other = ById(doc, "other");
        disabledBtn = ById(doc, "disabledBtn"); tabDiv = ById(doc, "tabDiv"); tabSpan = ById(doc, "tabSpan");
        plain = ById(doc, "plain"); plainSpan = ById(doc, "plainSpan"); deep = ById(doc, "deep");
        log.Clear(); clicks.Clear();
        foreach (var e in new[] { htmlEl, bodyEl, root, panel, a, b, spanA, spanB, btn, btnSpan, other, disabledBtn, tabDiv, tabSpan, plain, plainSpan, deep }) Wire(e);
        c = new PointerController(Hit, el => clicks.Add(el));
    }

    [Test] public void EnterSetsHoverOnChain() { c.Move(5, 5); Assert.IsTrue(HasHov(spanA)); Assert.IsTrue(HasHov(a)); Assert.IsTrue(HasHov(panel)); Assert.IsFalse(HasHov(b)); Assert.AreSame(spanA, c.Hovered); }
    [Test] public void EnterOrderOutermostFirst() { c.Move(5, 5); Assert.AreEqual("enter:html,enter:body,enter:root,enter:panel,enter:a,enter:spanA", string.Join(",", log)); }
    [Test] public void LeaveOrderInnermostFirst() { c.Move(5, 5); log.Clear(); c.Move(5, 105); Assert.AreEqual("leave:spanA,leave:a,leave:panel", string.Join(",", log)); Assert.IsTrue(HasHov(root)); Assert.IsFalse(HasHov(spanA)); }
    [Test] public void MoveInsideSameFiresNothing() { c.Move(5, 5); log.Clear(); c.Move(7, 7); Assert.AreEqual("", string.Join(",", log)); }
    [Test] public void MoveInsideSameAllocatesNothing() { c.Move(5, 5); long before = GC.GetAllocatedBytesForCurrentThread(); c.Move(6, 6); c.Move(8, 3); long alloc = GC.GetAllocatedBytesForCurrentThread() - before; Assert.AreEqual(0, alloc); }
    [Test] public void OddCoordinatesStillHit() { c.Move(3, 7); Assert.AreSame(spanA, c.Hovered); }
    [Test] public void HugeCoordinatesDoNotThrow() { Assert.DoesNotThrow(() => c.Move(1e9f, 1e9f)); Assert.AreSame(root, c.Hovered); }
    [Test] public void NegativeMovesOutside() { c.Move(5, 5); c.Move(-1, -1); Assert.IsNull(c.Hovered); AssertChainHover(null); }
    [Test] public void NaNMoveLeaves() { c.Move(5, 5); c.Move(float.NaN, 5); Assert.IsNull(c.Hovered); AssertChainHover(null); }
    [Test] public void InfinityMoveLeaves() { c.Move(5, 5); c.Move(float.PositiveInfinity, 0); Assert.IsNull(c.Hovered); }
    [Test] public void LeaveClearsHoverAndEvents() { c.Move(5, 5); log.Clear(); c.Leave(); Assert.IsNull(c.Hovered); Assert.AreEqual("leave:spanA,leave:a,leave:panel,leave:root,leave:body,leave:html", string.Join(",", log)); }
    [Test] public void LeaveTwiceIsHarmless() { c.Leave(); c.Leave(); Assert.IsNull(c.Hovered); }
    [Test] public void DownSetsActiveChain() { c.Move(230, 40); c.Down(0); Assert.IsTrue(HasAct(btnSpan)); Assert.IsTrue(HasAct(btn)); Assert.IsFalse(HasAct(other)); }
    [Test] public void DownEventCarriesPointAndButton() { c.Move(230, 40); log.Clear(); c.Down(0); Assert.AreEqual("down:btnSpan@230,40/b0", log[0]); Assert.IsTrue(log.Contains("down:btn@230,40/b0")); }
    [Test] public void UpOnButtonEdgeAfterPressOnSpanIsClick() { c.Move(230, 40); c.Down(0); c.Move(290, 70); Assert.AreSame(btn, c.Hovered); Assert.IsTrue(HasAct(btn)); Assert.IsFalse(HasAct(btnSpan)); c.Up(0); Assert.AreEqual(1, clicks.Count); }
    [Test] public void ClickTargetReportedIsUnderPointer() { c.Move(230, 40); c.Down(0); c.Move(290, 70); c.Up(0); Assert.AreSame(btn, clicks[0]); }
    [Test] public void ReleaseOnNeighbourIsNoClick() { c.Move(230, 40); c.Down(0); c.Move(330, 40); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void ReleaseOnSameElementClicks() { c.Move(230, 40); c.Down(0); c.Up(0); Assert.AreEqual(1, clicks.Count); Assert.AreSame(btnSpan, clicks[0]); }
    [Test] public void UpClearsActive() { c.Move(230, 40); c.Down(0); c.Up(0); Assert.IsFalse(HasAct(btnSpan)); Assert.IsFalse(HasAct(btn)); }
    [Test] public void UpEventFires() { c.Move(230, 40); c.Down(0); log.Clear(); c.Up(0); Assert.IsTrue(log.Contains("up:btnSpan@230,40/b0")); }
    [Test] public void DisabledButtonNeverClicks() { c.Move(800, 40); c.Down(0); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void TabindexDivIsClickTarget() { c.Move(430, 40); c.Down(0); c.Move(480, 70); c.Up(0); Assert.AreEqual(1, clicks.Count); }
    [Test] public void PlainDivClicksOnFallback() { c.Move(540, 40); c.Down(0); c.Up(0); Assert.AreEqual(1, clicks.Count); }
    [Test] public void PreventDefaultOnDownBlocksClick() { btn.AddEventListener("pointerdown", ev => ev.PreventDefault()); c.Move(290, 70); c.Down(0); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void ButtonOneOnlyEventsNoClickNoActive() { c.Move(230, 40); log.Clear(); c.Down(1); Assert.IsFalse(HasAct(btnSpan)); c.Up(1); Assert.AreEqual(0, clicks.Count); Assert.IsTrue(log.Exists(s => s.StartsWith("down:btnSpan", StringComparison.Ordinal))); Assert.IsTrue(log.Exists(s => s.StartsWith("up:btnSpan", StringComparison.Ordinal))); }
    [Test] public void ButtonTwoOnlyEvents() { c.Move(230, 40); c.Down(2); c.Up(2); Assert.AreEqual(0, clicks.Count); }
    [Test] public void ButtonOutOfRangeIgnored() { c.Move(230, 40); Assert.DoesNotThrow(() => { c.Down(7); c.Up(7); c.Down(-3); c.Up(-3); }); Assert.AreEqual(0, clicks.Count); }
    [Test] public void SecondDownRestartsPress() { c.Move(230, 40); c.Down(0); c.Move(330, 40); c.Down(0); c.Up(0); Assert.AreEqual(1, clicks.Count); }
    [Test] public void UpWithoutDownDoesNotClick() { c.Move(230, 40); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void DownOutsideThenUpInsideNoClick() { c.Down(0); c.Move(230, 40); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void LeaveThenUpNoClick() { c.Move(230, 40); c.Down(0); c.Leave(); Assert.IsFalse(HasAct(btn)); c.Up(0); Assert.AreEqual(0, clicks.Count); }
    [Test] public void MoveAwayAndBackKeepsActive() { c.Move(230, 40); c.Down(0); c.Move(330, 40); Assert.IsFalse(HasAct(btn)); c.Move(230, 40); Assert.IsTrue(HasAct(btn)); Assert.IsTrue(HasAct(btnSpan)); c.Up(0); Assert.AreEqual(1, clicks.Count); }
    [Test] public void RefreshFollowsMovedHit() { Func<float,float,Element> moved = (x, y) => x < 100 && y < 10 ? spanB : root; var c2 = new PointerController(moved, el => clicks.Add(el)); c2.Move(5, 5); Assert.AreSame(spanB, c2.Hovered); c2.Refresh(); Assert.IsTrue(HasHov(spanB)); Assert.IsFalse(HasHov(spanA)); }
    [Test] public void RefreshOutsideIsNoOp() { Assert.DoesNotThrow(() => c.Refresh()); Assert.IsNull(c.Hovered); }
    [Test] public void ReentrantRemoveDuringEnterDoesNotThrow() { spanA.AddEventListener("pointerenter", ev => spanA.Remove()); Assert.DoesNotThrow(() => c.Move(5, 5)); c.Refresh(); Assert.IsFalse(HasHov(spanA)); }
    [Test] public void ReentrantLeaveDuringDownDoesNotThrow() { btnSpan.AddEventListener("pointerdown", ev => c.Leave()); c.Move(230, 40); Assert.DoesNotThrow(() => c.Down(0)); Assert.IsFalse(HasAct(btnSpan)); }
    [Test] public void ReentrantMoveDuringDownDoesNotThrow() { btnSpan.AddEventListener("pointerdown", ev => c.Move(330, 40)); c.Move(230, 40); Assert.DoesNotThrow(() => c.Down(0)); }
    [Test] public void HandlerRemovingPressedElementBlocksClick() { btnSpan.AddEventListener("pointerdown", ev => btnSpan.Remove()); c.Move(230, 40); Assert.DoesNotThrow(() => { c.Down(0); c.Up(0); }); Assert.AreEqual(0, clicks.Count); }
    [Test] public void ChainHoverAfterMoves() { c.Move(5, 5); AssertChainHover(spanA); c.Move(35, 5); AssertChainHover(spanB); c.Move(230, 40); AssertChainHover(btnSpan); c.Move(-5, -5); AssertChainHover(null); }
    [Test] public void SeededFuzzHoverChainInvariant() {
        var rng = new SeededRandom(1234);
        for (int i = 0; i < 3000; i++) {
            int op = rng.Next(6);
            float x = rng.Next(-50, 950); float y = rng.Next(-50, 550);
            if (rng.Next(20) == 0) x = float.NaN;
            if (op == 0) c.Move(x, y); else if (op == 1) c.Down(rng.Next(-2, 6)); else if (op == 2) c.Up(rng.Next(-2, 6)); else if (op == 3) c.Leave(); else if (op == 4) c.Refresh(); else c.Move(x, y);
            AssertChainHover(c.Hovered);
            if (c.Hovered == null) { foreach (var e in new[] { htmlEl, bodyEl, root, panel, a, b, spanA, spanB, btn, btnSpan, other, disabledBtn, tabDiv, tabSpan, plain, plainSpan, deep }) Assert.IsFalse(HasAct(e), "Active while outside"); }
        }
    }
    [Test] public void LoadManyMovesComplete() { for (int i = 0; i < 5000; i++) { c.Move(200 + (i % 120), 20 + (i % 50)); c.Down(0); c.Up(0); } Assert.IsNotNull(c.Hovered); }
}
