using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Event dispatch: bubbling order, stop, preventDefault, and listener mutation during dispatch.</summary>
[TestFixture]
public class DomEventTests
{
    /// <summary>Parse.</summary>
    private static Document Parse(string html)
    {
        return HtmlParser.Parse(html, "test.html", new DiagnosticBag());
    }

    /// <summary>Dispatch bubbles target to root in order.</summary>
    [Test]
    public void Dispatch_BubblesTargetToRootInOrder()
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
        Assert.AreEqual(new[] { "btn:btn:btn", "mid", "outer", "body", "html" }, order.ToArray());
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
    public void Dispatch_StopPropagationHaltsBubbling()
    {
        var doc = Parse("<body><div id=outer><button id=btn>go</button></div></body>");
        var order = new List<string>();
        doc.GetElementById("btn").AddEventListener("click", e => { order.Add("btn"); e.StopPropagation(); });
        doc.GetElementById("outer").AddEventListener("click", e => order.Add("outer"));
        doc.GetElementById("btn").DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(new[] { "btn" }, order.ToArray());
    }

    /// <summary>Dispatch prevent default returns false.</summary>
    [Test]
    public void Dispatch_PreventDefaultReturnsFalse()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        doc.GetElementById("btn").AddEventListener("click", e => e.PreventDefault());
        var ev = new UiEvent("click");
        Assert.IsFalse(doc.GetElementById("btn").DispatchEvent(ev));
        Assert.IsTrue(ev.DefaultPrevented);
    }

    /// <summary>Dispatch non bubbling event stays at target.</summary>
    [Test]
    public void Dispatch_NonBubblingEvent_StaysAtTarget()
    {
        var doc = Parse("<body><div id=outer><button id=btn>go</button></div></body>");
        var order = new List<string>();
        doc.GetElementById("btn").AddEventListener("focus", e => order.Add("btn"));
        doc.GetElementById("outer").AddEventListener("focus", e => order.Add("outer"));
        doc.GetElementById("btn").DispatchEvent(new UiEvent("focus", bubbles: false));
        Assert.AreEqual(new[] { "btn" }, order.ToArray());
    }

    /// <summary>Dispatch handler removing another handler uses snapshot.</summary>
    [Test]
    public void Dispatch_HandlerRemovingAnotherHandler_UsesSnapshot()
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

    /// <summary>Dispatch no listeners does not throw.</summary>
    [Test]
    public void Dispatch_NoListeners_DoesNotThrow()
    {
        var doc = Parse("<body><button id=btn>go</button></body>");
        Assert.IsTrue(doc.GetElementById("btn").DispatchEvent(new UiEvent("click")));
    }

    /// <summary>Remove event listener stops future calls.</summary>
    [Test]
    public void RemoveEventListener_StopsFutureCalls()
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
