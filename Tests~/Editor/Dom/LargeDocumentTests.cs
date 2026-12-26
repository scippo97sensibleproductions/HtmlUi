using System.Diagnostics;
using System.Text;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Dom;

/// <summary>Deep nesting, many ids and large removals.</summary>
[TestFixture]
public class LargeDocumentTests
{
    /// <summary>Stray end tags below the depth limit close nothing.</summary>
    [Test]
    public void StrayEndTagsBelowTheDepthLimitCloseNothing()
    {
        var sb = new StringBuilder("<body>");
        for (int i = 0; i < 520; i++) sb.Append("<div>");
        sb.Append("</b></i></u>");
        for (int i = 0; i < 520; i++) sb.Append("</div>");
        sb.Append("<p id=x>after</p></body>");
        var doc = HtmlParser.Parse(sb.ToString(), "t.html", new DiagnosticBag());
        Assert.AreSame(doc.Body, doc.GetElementById("x").Parent);
    }

    /// <summary>Nesting stops at the limit.</summary>
    [Test]
    public void NestingStopsAtTheLimit()
    {
        var sb = new StringBuilder("<body>");
        for (int i = 0; i < 600; i++) sb.Append("<div>");
        var doc = HtmlParser.Parse(sb.ToString(), "t.html", new DiagnosticBag());
        int deepest = 0;
        foreach (var element in doc.AllElements())
        {
            int depth = 0;
            for (var e = element.ParentElement; e != null; e = e.ParentElement) depth++;
            if (depth > deepest) deepest = depth;
        }
        Assert.LessOrEqual(deepest, 512);
    }

    /// <summary>Flattened end tags do not close real elements.</summary>
    [Test]
    public void FlattenedEndTags_DoNotCloseRealElements()
    {
        var sb = new StringBuilder("<body>");
        for (int i = 0; i < 600; i++) sb.Append("<div>");
        for (int i = 0; i < 600; i++) sb.Append("</div>");
        sb.Append("<p id=x>after</p></b></body>");
        var bag = new DiagnosticBag();
        var doc = HtmlParser.Parse(sb.ToString(), "t.html", bag);
        var x = doc.GetElementById("x");
        Assert.IsNotNull(x);
        Assert.AreSame(doc.Body, x.Parent);
        bool reported = false;
        foreach (var item in bag.Items) if (item.Code == "HTML001") reported = true;
        Assert.IsTrue(reported, "stray </b> must be reported once the flattened count reaches zero");
    }

    /// <summary>A copy brings its ids.</summary>
    [Test]
    public void ACopyBringsItsIds()
    {
        var doc = HtmlParser.Parse("<body><div id=a><b id=kid>x</b></div></body>", "t.html", new DiagnosticBag());
        var original = doc.GetElementById("a");
        var copy = (Element)original.CloneNode(true);
        original.Remove();
        Assert.IsNull(doc.GetElementById("kid"));
        doc.Body.AppendChild(copy);
        Assert.AreSame(copy, doc.GetElementById("kid").Parent);
    }

    /// <summary>Parse many ids is fast.</summary>
    [Test]
    public void ParseManyIds_IsFast()
    {
        var sb = new StringBuilder("<body>");
        for (int i = 0; i < 20000; i++) sb.Append("<div id=e").Append(i).Append("></div>");
        sb.Append("</body>");
        var bag = new DiagnosticBag();
        var sw = Stopwatch.StartNew();
        var doc = HtmlParser.Parse(sb.ToString(), "t.html", bag);
        sw.Stop();
        Assert.IsNotNull(doc.GetElementById("e19999"));
        Assert.Less(sw.ElapsedMilliseconds, 1000, "parsing 20000 ids took " + sw.ElapsedMilliseconds + " ms");
    }

    /// <summary>Unregister large subtree is fast.</summary>
    [Test]
    public void UnregisterLargeSubtree_IsFast()
    {
        var sb = new StringBuilder("<body><div id=host>");
        for (int i = 0; i < 5000; i++) sb.Append("<span id=s").Append(i).Append("></span>");
        sb.Append("</div></body>");
        var doc = HtmlParser.Parse(sb.ToString(), "t.html", new DiagnosticBag());
        var host = doc.GetElementById("host");
        var sw = Stopwatch.StartNew();
        host.Remove();
        sw.Stop();
        Assert.IsNull(doc.GetElementById("s4999"));
        Assert.Less(sw.ElapsedMilliseconds, 200, "removing 5000 ids took " + sw.ElapsedMilliseconds + " ms");
    }

    /// <summary>Insert before self is no op.</summary>
    [Test]
    public void InsertBeforeSelf_IsNoOp()
    {
        var doc = HtmlParser.Parse("<body><div id=a><span id=b></span></div></body>", "t.html", new DiagnosticBag());
        var a = doc.GetElementById("a");
        var b = doc.GetElementById("b");
        Assert.DoesNotThrow(() => a.InsertBefore(b, b));
        Assert.AreSame(a, b.Parent);
        Assert.AreEqual(1, a.ChildElementsCount());
    }
}

/// <summary>Count helper for the fix3 tests.</summary>
internal static class Fix3Helpers
{
    /// <summary>Child elements count.</summary>
    internal static int ChildElementsCount(this Element el)
    {
        int n = 0;
        foreach (var _ in el.ChildElements) n++;
        return n;
    }
}
