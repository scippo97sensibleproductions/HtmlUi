using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Event dispatch: bubbling order, stop, preventDefault, and listener mutation during dispatch.</summary>
[TestFixture]
internal class DomEventTests
{
    private static readonly string[] ExpectedDispatchBubblesTargetToRootInOrder = new[] { "btn:btn:btn", "mid", "outer", "body", "html" };
    private static readonly string[] ExpectedDispatchStopPropagationHaltsBubbling = new[] { "btn" };
    /// <summary>Parse.</summary>
    private static Document Parse(string html)
    {
        return HtmlParser.Parse(html, "test.html", new DiagnosticBag());
    }

    /// <summary>Dispatch bubbles target to root in order.</summary>
    [Test]
    public void DispatchBubblesTargetToRootInOrder()
    {
        var doc = Parse("<body><div id=outer><div id=mid><button id=btn>go</button></div></div></body>");
        var order = new List<string>();
        doc.GetElementById("btn").AddEventListener("click", e => order.Add("btn:" + e.CurrentTarget.Id + ":" + e.Target.Id));
        doc.GetElementById("mid").AddEventListener("click", e => order.Add("mid"));
        doc.GetElementById("outer").AddEventListener("click", e => order.Add("outer"));
        doc.Body.AddEventListener("click", e => order.Add("body"));
        doc.Root.AddEventListener("click", e => order.Add("html"));
        bool ok = doc.GetElementById("btn").DispatchEvent(new UiEvent("click"));
        Assert.IsTrue(ok);
        Assert.AreEqual(ExpectedDispatchBubblesTargetToRootInOrder, order.ToArray());
    }

    /// <summary>A handler that removes its element does not cut the event short.</summary>
    [Test]
    public void AHandlerThatRemovesItsElementDoesNotCutTheEventShort()
    {
        var doc = Parse("<body><div id=outer><button id=btn>go</button></div></body>");
        bool reached = false;
        doc.GetElementById("btn").OnClick(() => doc.GetElementById("btn").Remove());
        doc.GetElementById("outer").OnClick(() => reached = true);
        doc.GetElementById("btn").DispatchEvent(new UiEvent("click"));
        Assert.IsTrue(reached);
    }

    /// <summary>Dispatch stop propagation halts bubbling.</summary>
    [Test]
    public void DispatchStopPropagationHaltsBubbling()
    {
        var doc = Parse("<body><div id=outer><button id=btn>go</button></div></body>");
        var order = new List<string>();
        doc.GetElementById("btn").AddEventListener("click", e => { order.Add("btn"); e.StopPropagation(); });
        doc.GetElementById("outer").AddEventListener("click", e => order.Add("outer"));
        doc.GetElementById("btn").DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(ExpectedDispatchStopPropagationHaltsBubbling, order.ToArray());
    }

    /// <summary>Dispatch prevent default returns false.</summary>
    [Test]
    public void DispatchPreventDefaultReturnsFalse()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        doc.GetElementById("btn").AddEventListener("click", e => e.PreventDefault());
        var ev = new UiEvent("click");
        Assert.IsFalse(doc.GetElementById("btn").DispatchEvent(ev));
        Assert.IsTrue(ev.DefaultPrevented);
    }

    /// <summary>Dispatch non bubbling event stays at target.</summary>
    [Test]
    public void DispatchNonBubblingEventStaysAtTarget()
    {
        var doc = Parse("<body><div id=outer><button id=btn>go</button></div></body>");
        var order = new List<string>();
        doc.GetElementById("btn").AddEventListener("focus", e => order.Add("btn"));
        doc.GetElementById("outer").AddEventListener("focus", e => order.Add("outer"));
        doc.GetElementById("btn").DispatchEvent(new UiEvent("focus", bubbles: false));
        Assert.AreEqual(ExpectedDispatchStopPropagationHaltsBubbling, order.ToArray());
    }

    /// <summary>Dispatch handler removing another handler uses snapshot.</summary>
    [Test]
    public void DispatchHandlerRemovingAnotherHandlerUsesSnapshot()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        var btn = doc.GetElementById("btn");
        int calls = 0;
        System.Action<UiEvent> second = e => calls += 10;
        btn.AddEventListener("click", e => { calls += 1; btn.RemoveEventListener("click", second); });
        btn.AddEventListener("click", second);
        btn.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(11, calls);
        calls = 0;
        btn.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, calls);
    }

    /// <summary>A listener dispatching its own event from inside itself is cut off instead of overflowing the stack.</summary>
    [Test]
    public void DispatchHandlerRedispatchingItselfIsCutOff()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        var btn = doc.GetElementById("btn");
        int calls = 0;
        Action<UiEvent> loop = e => { calls++; btn.DispatchEvent(new UiEvent("click")); };
        btn.AddEventListener("click", loop);
        Assert.IsTrue(btn.DispatchEvent(new UiEvent("click")));
        Assert.Greater(calls, 0);
        Assert.LessOrEqual(calls, Document.MaxDispatchDepth);
        Assert.AreEqual(1, doc.Diagnostics.Items.Count(d => d.Code == "HTML010"));
        // Depth came back down, so the page still dispatches afterwards.
        btn.RemoveEventListener("click", loop);
        int other = 0;
        btn.AddEventListener("click", _ => other++);
        btn.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, other);
    }

    /// <summary>A dispatch whose listener throws still leaves the depth usable for the next dispatch.</summary>
    [Test]
    public void DispatchHandlerThrowingStillUnwinds()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        var btn = doc.GetElementById("btn");
        Action<UiEvent> boom = _ => throw new InvalidOperationException("boom");
        btn.AddEventListener("click", boom);
        Assert.DoesNotThrow(() => btn.DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(1, doc.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        btn.RemoveEventListener("click", boom);
        int other = 0;
        btn.AddEventListener("click", _ => other++);
        Assert.IsTrue(btn.DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(1, other);
    }

    /// <summary>Dispatch no listeners does not throw.</summary>
    [Test]
    public void DispatchNoListenersDoesNotThrow()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        Assert.IsTrue(doc.GetElementById("btn").DispatchEvent(new UiEvent("click")));
    }

    /// <summary>Remove event listener stops future calls.</summary>
    [Test]
    public void RemoveEventListenerStopsFutureCalls()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        var btn = doc.GetElementById("btn");
        int calls = 0;
        System.Action<UiEvent> handler = e => calls++;
        btn.AddEventListener("click", handler);
        btn.DispatchEvent(new UiEvent("click"));
        btn.RemoveEventListener("click", handler);
        btn.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, calls);
    }
}
