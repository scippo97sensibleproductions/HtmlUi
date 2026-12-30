using System.Collections.Generic;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Dom;

/// <summary>Direct tests for the internal building blocks behind Element and the parser.</summary>
[TestFixture]
internal class InternalTypesTests
{
    private static readonly string[] ExpectedAttributeMapPreservesInsertionOrderAndReportsChanges = new[] { "b", "a" };
    /// <summary>Make element.</summary>
    private static Element MakeElement(Document doc, string tag, string id = "")
    {
        var el = doc.CreateElement(tag);
        if (id.Length > 0) el.Id = id;
        return el;
    }

    /// <summary>Attribute map preserves insertion order and reports changes.</summary>
    [Test]
    public void AttributeMapPreservesInsertionOrderAndReportsChanges()
    {
        var map = new HtmlUi.Dom.AttributeMap();
        Assert.IsTrue(map.Set("b", "2"));
        Assert.IsTrue(map.Set("a", "1"));
        Assert.IsFalse(map.Set("a", "1"));
        Assert.IsTrue(map.Set("a", "9"));
        Assert.AreEqual(2, map.Count);
        var keys = new List<string>();
        foreach (var kv in map) keys.Add(kv.Key);
        Assert.AreEqual(ExpectedAttributeMapPreservesInsertionOrderAndReportsChanges, keys.ToArray());
        Assert.IsTrue(map.Remove("b"));
        Assert.IsFalse(map.Remove("b"));
        Assert.AreEqual("9", map["a"]);
    }

    /// <summary>Open elements implied closes and pops.</summary>
    [Test]
    public void OpenElementsImpliedClosesAndPops()
    {
        var doc = HtmlParser.Parse("<body></body>", "t", new DiagnosticBag());
        var open = new HtmlUi.Dom.OpenElements();
        var ul = MakeElement(doc, "ul");
        var li1 = MakeElement(doc, "li");
        var li2 = MakeElement(doc, "li");
        open.Push(ul);
        open.Push(li1);
        Assert.AreSame(li1, open.Current);
        open.ApplyImpliedClose("li");
        Assert.AreSame(ul, open.Current);
        open.Push(li2);
        Assert.AreSame(li2, open.Current);
        open.PopAt(0);
        Assert.AreEqual(0, open.Count);
        Assert.IsNull(open.Current);
    }

    /// <summary>Open elements block closes paragraph.</summary>
    [Test]
    public void OpenElementsBlockClosesParagraph()
    {
        var doc = HtmlParser.Parse("<body></body>", "t", new DiagnosticBag());
        var open = new HtmlUi.Dom.OpenElements();
        var p = MakeElement(doc, "p");
        var div = MakeElement(doc, "div");
        open.Push(p);
        open.ApplyImpliedClose("div");
        Assert.AreEqual(0, open.Count);
        open.Push(div);
        Assert.AreSame(div, open.Current);
    }

    /// <summary>Element id index register rename and lookup.</summary>
    [Test]
    public void ElementIdIndexRegisterRenameAndLookup()
    {
        var doc = HtmlParser.Parse("<body><div id=host></div></body>", "t", new DiagnosticBag());
        var host = doc.GetElementById("host");
        var child = MakeElement(doc, "span", "kid");
        host.AppendChild(child);
        Assert.AreSame(child, doc.GetElementById("kid"));
        child.Id = "renamed";
        Assert.IsNull(doc.GetElementById("kid"));
        Assert.AreSame(child, doc.GetElementById("renamed"));
        child.Remove();
        Assert.IsNull(doc.GetElementById("renamed"));
    }

    /// <summary>Document diagnostics is the parse bag.</summary>
    [Test]
    public void DocumentDiagnosticsIsTheParseBag()
    {
        var bag = new DiagnosticBag();
        var doc = HtmlParser.Parse("<body><div></div></body>", "t.html", bag);
        Assert.AreSame(bag, doc.Diagnostics);
        var host = doc.CreateElement("div");
        doc.Body.AppendChild(host);
        int before = bag.Items.Count;
        host.InnerHtml = "</span>";
        Assert.Greater(bag.Items.Count, before);
    }

    /// <summary>Diagnostic bag caps at1000 and counts dropped.</summary>
    [Test]
    public void DiagnosticBagCapsAt1000AndCountsDropped()
    {
        var bag = new DiagnosticBag();
        for (int i = 0; i < 1500; i++) bag.Warn("X", "m" + i, "", "t", 1, 1);
        Assert.AreEqual(1000, bag.Items.Count);
        Assert.AreEqual(501, bag.Dropped);
        StringAssert.Contains("Too many problems; the rest is not listed.", bag.Items[bag.Items.Count - 1].Message);
        Assert.IsFalse(bag.HasErrors);
    }

    /// <summary>Diagnostic bag has errors counts dropped errors.</summary>
    [Test]
    public void DiagnosticBagHasErrorsCountsDroppedErrors()
    {
        var bag = new DiagnosticBag();
        for (int i = 0; i < 1000; i++) bag.Warn("X", "w", "", "t", 1, 1);
        bag.Error("E", "boom", "", "t", 1, 1);
        Assert.IsTrue(bag.HasErrors);
        Assert.Greater(bag.Dropped, 0);
    }

    /// <summary>Flattened end tags do not report h t m l001.</summary>
    [Test]
    public void FlattenedEndTagsDoNotReportHTML001()
    {
        var sb = new System.Text.StringBuilder("<body>");
        for (int i = 0; i < 600; i++) sb.Append("<div>");
        sb.Append('x');
        for (int i = 0; i < 600; i++) sb.Append("</div>");
        sb.Append("</body>");
        var bag = new DiagnosticBag();
        Assert.DoesNotThrow(() => HtmlParser.Parse(sb.ToString(), "t.html", bag));
        foreach (var item in bag.Items)
            Assert.AreNotEqual("HTML001", item.Code, "flattened end tags must stay silent");
    }

    /// <summary>Area and source are recognised not supported.</summary>
    [Test]
    public void AreaAndSourceAreRecognisedNotSupported()
    {
        var bag = new DiagnosticBag();
        HtmlParser.Parse("<body><area><source></body>", "t.html", bag);
        int count = 0;
        foreach (var item in bag.Items)
            if (item.Code == "HTML004") { count++; StringAssert.Contains("is not supported", item.Message); }
        Assert.AreEqual(2, count);
    }
}
