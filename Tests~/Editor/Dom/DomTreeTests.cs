using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Tree mutation rules: reparenting, ancestor cycles, detach, and TextContent.</summary>
[TestFixture]
public class DomTreeTests
{
    /// <summary>Parse.</summary>
    private static Document Parse(string html, out DiagnosticBag bag)
    {
        bag = new DiagnosticBag();
        return HtmlParser.Parse(html, "test.html", bag);
    }

    /// <summary>By id.</summary>
    private static Element ById(Document doc, string id) => doc.GetElementById(id);

    /// <summary>Child elements.</summary>
    private static List<Element> ChildElements(Element el)
    {
        var list = new List<Element>();
        foreach (var c in el.ChildElements) list.Add(c);
        return list;
    }

    /// <summary>Append child removes from previous parent.</summary>
    [Test]
    public void AppendChild_RemovesFromPreviousParent()
    {
        var doc = Parse("<body><div id=a><span id=x></span></div><div id=b></div></body>", out _);
        var a = ById(doc, "a");
        var b = ById(doc, "b");
        var x = ById(doc, "x");
        b.AppendChild(x);
        Assert.AreEqual(0, ChildElements(a).Count);
        Assert.AreEqual(1, ChildElements(b).Count);
        Assert.AreSame(b, x.Parent);
    }

    /// <summary>Insert ancestor into descendant throws.</summary>
    [Test]
    public void InsertAncestorIntoDescendant_Throws()
    {
        var doc = Parse("<body><div id=a><div id=b></div></div></body>", out _);
        var a = ById(doc, "a");
        var b = ById(doc, "b");
        Assert.Throws<InvalidOperationException>(() => b.AppendChild(a));
    }

    /// <summary>Insert self throws.</summary>
    [Test]
    public void InsertSelf_Throws()
    {
        var doc = Parse("<body><div id=a></div></body>", out _);
        var a = ById(doc, "a");
        Assert.Throws<InvalidOperationException>(() => a.AppendChild(a));
    }

    /// <summary>Remove detaches and clears parent.</summary>
    [Test]
    public void Remove_DetachesAndClearsParent()
    {
        var doc = Parse("<body><div id=a><span id=x>hi</span></div></body>", out _);
        var x = ById(doc, "x");
        doc.ClearDirty();
        x.Remove();
        Assert.IsNull(x.Parent);
        Assert.IsNull(doc.GetElementById("x"));
        Assert.IsTrue((doc.Dirty & DirtyFlags.Structure) != 0);
    }

    /// <summary>Remove child removes direct child.</summary>
    [Test]
    public void RemoveChild_RemovesDirectChild()
    {
        var doc = Parse("<body><div id=a><span id=x></span><span id=y></span></div></body>", out _);
        var a = ById(doc, "a");
        var y = ById(doc, "y");
        a.RemoveChild(ById(doc, "x"));
        Assert.AreEqual(1, ChildElements(a).Count);
        Assert.AreSame(y, ChildElements(a)[0]);
    }

    /// <summary>Insert before places at right index.</summary>
    [Test]
    public void InsertBefore_PlacesAtRightIndex()
    {
        var doc = Parse("<body><div id=a><span id=x></span><span id=z></span></div></body>", out _);
        var a = ById(doc, "a");
        var y = doc.CreateElement("span");
        y.Id = "y";
        a.InsertBefore(y, ById(doc, "z"));
        var kids = ChildElements(a);
        Assert.AreEqual(3, kids.Count);
        Assert.AreEqual("y", kids[1].Id);
    }

    /// <summary>Text content getter concatenates descendants.</summary>
    [Test]
    public void TextContent_GetterConcatenatesDescendants()
    {
        var doc = Parse("<body><div id=t>Hello <b>brave</b> world</div></body>", out _);
        Assert.AreEqual("Hello brave world", ById(doc, "t").TextContent);
    }

    /// <summary>Text content setter replaces children with one text node.</summary>
    [Test]
    public void TextContent_SetterReplacesChildrenWithOneTextNode()
    {
        var doc = Parse("<body><div id=t><b>x</b><i>y</i></div></body>", out _);
        var t = ById(doc, "t");
        t.TextContent = "plain";
        Assert.AreEqual(1, t.Children.Count);
        Assert.IsInstanceOf<TextNode>(t.Children[0]);
        Assert.AreEqual("plain", ((TextNode)t.Children[0]).Data);
    }

    /// <summary>Text content setter same value does nothing.</summary>
    [Test]
    public void TextContent_SetterSameValue_DoesNothing()
    {
        var doc = Parse("<body><div id=t>same</div></body>", out _);
        var t = ById(doc, "t");
        doc.ClearDirty();
        Node child = t.Children[0];
        t.TextContent = "same";
        Assert.AreEqual(DirtyFlags.None, doc.Dirty);
        Assert.AreSame(child, t.Children[0]);
    }

    /// <summary>Text content setter empty clears children.</summary>
    [Test]
    public void TextContent_SetterEmpty_ClearsChildren()
    {
        var doc = Parse("<body><div id=t><b>x</b></div></body>", out _);
        var t = ById(doc, "t");
        t.TextContent = "";
        Assert.AreEqual(0, t.Children.Count);
    }

    /// <summary>Text node data change invalidates layout only.</summary>
    [Test]
    public void TextNodeData_ChangeInvalidatesLayoutOnly()
    {
        var doc = Parse("<body><p id=t>old</p></body>", out _);
        var t = ById(doc, "t");
        var text = (TextNode)t.Children[0];
        doc.ClearDirty();
        text.Data = "new";
        Assert.AreEqual(DirtyFlags.Layout, doc.Dirty);
        text.Data = "";
        Assert.AreEqual(DirtyFlags.Layout | DirtyFlags.Structure, doc.Dirty, "p:empty may match now");
    }

    /// <summary>Text node data same value no dirty.</summary>
    [Test]
    public void TextNodeData_SameValue_NoDirty()
    {
        var doc = Parse("<body><p id=t>same</p></body>", out _);
        var text = (TextNode)ById(doc, "t").Children[0];
        doc.ClearDirty();
        text.Data = "same";
        Assert.AreEqual(DirtyFlags.None, doc.Dirty);
    }

    /// <summary>Detached mutations do not dirty.</summary>
    [Test]
    public void DetachedMutations_DoNotDirty()
    {
        var doc = Parse("<body><p>hi</p></body>", out _);
        doc.ClearDirty();
        var el = doc.CreateElement("div");
        el.AppendChild(doc.CreateTextNode("x"));
        el.SetAttribute("class", "on");
        el.State = ElementState.Hover;
        Assert.AreEqual(DirtyFlags.None, doc.Dirty);
    }

    /// <summary>Clone node deep copies subtree shallow does not.</summary>
    [Test]
    public void CloneNode_DeepCopiesSubtree_ShallowDoesNot()
    {
        var doc = Parse("<body><div id=t class=a><span>text</span></div></body>", out _);
        var t = ById(doc, "t");
        var shallow = (Element)t.CloneNode(false);
        Assert.AreEqual(0, shallow.Children.Count);
        var deep = (Element)t.CloneNode(true);
        Assert.AreEqual(1, deep.Children.Count);
        Assert.AreEqual("text", deep.TextContent);
        Assert.IsTrue(deep.ClassList.Contains("a"));
        Assert.IsNull(deep.Parent);
    }

    /// <summary>Clone node does not copy listeners or transient state.</summary>
    [Test]
    public void CloneNode_DoesNotCopyListenersOrTransientState()
    {
        var doc = Parse("<body><button id=t>go</button></body>", out _);
        var t = ById(doc, "t");
        int calls = 0;
        t.AddEventListener("click", e => calls++);
        t.State = ElementState.Hover | ElementState.Focus | ElementState.Disabled | ElementState.Checked;
        var clone = (Element)t.CloneNode(false);
        Assert.AreEqual(ElementState.Disabled | ElementState.Checked, clone.State);
        clone.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(0, calls);
        t.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual(1, calls);
    }

    /// <summary>Closest finds self then ancestors.</summary>
    [Test]
    public void Closest_FindsSelfThenAncestors()
    {
        var doc = Parse("<body><div id=outer><div id=inner><span id=s></span></div></div></body>", out _);
        var s = ById(doc, "s");
        Assert.AreSame(s, s.Closest(e => e.Id == "s"));
        Assert.AreSame(ById(doc, "inner"), s.Closest(e => e.Id == "inner"));
        Assert.AreSame(ById(doc, "outer"), s.Closest(e => e.Id == "outer"));
        Assert.IsNull(s.Closest(e => e.Id == "nope"));
    }

    /// <summary>Child elements skips text nodes.</summary>
    [Test]
    public void ChildElements_SkipsTextNodes()
    {
        var doc = Parse("<body><div id=t>text<span></span>more<p></p></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreEqual(2, ChildElements(t).Count);
    }

    /// <summary>All elements returns tree order.</summary>
    [Test]
    public void AllElements_ReturnsTreeOrder()
    {
        var doc = Parse("<body><div id=a><span id=b></span></div><p id=c></p></body>", out _);
        var ids = new List<string>();
        foreach (var el in doc.AllElements()) ids.Add(el.Id ?? "");
        Assert.AreEqual(new[] { "", "", "", "a", "b", "c" }, ids.ToArray());
    }
}
