using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Attribute, class, state, style-declaration and id-index behaviour.</summary>
[TestFixture]
internal class DomAttributeTests
{
    private static readonly string[] ExpectedAttributesPreserveInsertionOrder = new[] { "id", "b", "a", "c" };
    /// <summary>Parse.</summary>
    private static Document Parse(string html, out DiagnosticBag bag)
    {
        bag = new DiagnosticBag();
        return HtmlParser.Parse(html, "test.html", bag);
    }

    /// <summary>By id.</summary>
    private static Element ById(Document doc, string id) => doc.GetElementById(id);

    /// <summary>Attribute names are lowercased.</summary>
    [Test]
    public void AttributeNamesAreLowercased()
    {
        var doc = Parse("<body><div id=t DATA-X='1'></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreEqual("1", t.GetAttribute("data-x"));
        Assert.AreEqual("1", t.GetAttribute("DATA-X"));
    }

    /// <summary>Set attribute same value does not dirty.</summary>
    [Test]
    public void SetAttributeSameValueDoesNotDirty()
    {
        var doc = Parse("<body><div id=t title='hi'></div></body>", out _);
        var t = ById(doc, "t");
        doc.ClearDirty();
        t.SetAttribute("title", "hi");
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
        t.SetAttribute("title", "bye");
        Assert.IsTrue((doc.Dirty & DirtyKind.Style) != 0);
    }

    /// <summary>Set attribute remove absent does not dirty.</summary>
    [Test]
    public void SetAttributeRemoveAbsentDoesNotDirty()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        doc.ClearDirty();
        t.RemoveAttribute("title");
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
    }

    /// <summary>Id syncs with attribute both ways.</summary>
    [Test]
    public void IdSyncsWithAttributeBothWays()
    {
        var doc = Parse("<body><div id=one></div></body>", out _);
        var t = ById(doc, "one");
        Assert.IsNotNull(t);
        t.SetAttribute("id", "two");
        Assert.AreEqual("two", t.Id);
        Assert.IsNull(doc.GetElementById("one"));
        Assert.AreSame(t, doc.GetElementById("two"));
        t.Id = "three";
        Assert.AreEqual("three", t.GetAttribute("id"));
        Assert.AreSame(t, doc.GetElementById("three"));
    }

    /// <summary>Get element by id after removal surfaces duplicate.</summary>
    [Test]
    public void GetElementByIdAfterRemovalSurfacesDuplicate()
    {
        var doc = Parse("<body><div id=dup>first</div><div id=dup>second</div></body>", out _);
        var first = doc.GetElementById("dup");
        Assert.AreEqual("first", first.TextContent);
        first.Remove();
        var second = doc.GetElementById("dup");
        Assert.IsNotNull(second);
        Assert.AreEqual("second", second.TextContent);
    }

    /// <summary>Get element by id after detach and reattach.</summary>
    [Test]
    public void GetElementByIdAfterDetachAndReattach()
    {
        var doc = Parse("<body><div id=mover></div></body>", out _);
        var mover = ById(doc, "mover");
        mover.Remove();
        Assert.IsNull(doc.GetElementById("mover"));
        doc.Body.AppendChild(mover);
        Assert.AreSame(mover, doc.GetElementById("mover"));
    }

    /// <summary>Get element by id empty or missing returns null.</summary>
    [Test]
    public void GetElementByIdEmptyOrMissingReturnsNull()
    {
        var doc = Parse("<body><p>hi</p></body>", out _);
        Assert.IsNull(doc.GetElementById(""));
        Assert.IsNull(doc.GetElementById(null));
        Assert.IsNull(doc.GetElementById("missing"));
    }

    /// <summary>Class list add remove toggle sync attribute.</summary>
    [Test]
    public void ClassListAddRemoveToggleSyncAttribute()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        t.ClassList.Add("on");
        Assert.AreEqual("on", t.GetAttribute("class"));
        Assert.IsTrue(t.ClassList.Contains("on"));
        doc.ClearDirty();
        t.ClassList.Add("on");
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
        Assert.IsTrue(t.ClassList.Toggle("active"));
        Assert.AreEqual("on active", t.GetAttribute("class"));
        Assert.IsFalse(t.ClassList.Toggle("on"));
        Assert.AreEqual("active", t.GetAttribute("class"));
        t.ClassList.Set("active", false);
        Assert.IsFalse(t.HasAttribute("class"));
        Assert.AreEqual(0, t.ClassList.Names.Count);
    }

    /// <summary>Class attribute syncs into class list.</summary>
    [Test]
    public void ClassAttributeSyncsIntoClassList()
    {
        var doc = Parse("<body><div id=t class='a  b'></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreEqual(2, t.ClassList.Names.Count);
        Assert.IsTrue(t.ClassList.Contains("a"));
        Assert.IsTrue(t.ClassList.Contains("b"));
        doc.ClearDirty();
        t.SetAttribute("class", "a b");
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
    }

    /// <summary>State same value does not dirty.</summary>
    [Test]
    public void StateSameValueDoesNotDirty()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        doc.ClearDirty();
        t.State = ElementState.None;
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
        t.State = ElementState.Hover;
        Assert.IsTrue((doc.Dirty & DirtyKind.Style) != 0);
        doc.ClearDirty();
        t.State = ElementState.Hover;
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
    }

    /// <summary>Disabled and checked attributes set state bits.</summary>
    [Test]
    public void DisabledAndCheckedAttributesSetStateBits()
    {
        var doc = Parse("<body><input id=cb type=checkbox checked disabled></body>", out _);
        var cb = ById(doc, "cb");
        Assert.IsTrue((cb.State & ElementState.Checked) != 0);
        Assert.IsTrue((cb.State & ElementState.Disabled) != 0);
        cb.RemoveAttribute("checked");
        Assert.IsFalse((cb.State & ElementState.Checked) != 0);
        cb.SetAttribute("checked", "");
        Assert.IsTrue((cb.State & ElementState.Checked) != 0);
    }

    /// <summary>Toggle attribute reports presence.</summary>
    [Test]
    public void ToggleAttributeReportsPresence()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        Assert.IsTrue(t.ToggleAttribute("hidden", true));
        Assert.IsTrue(t.HasAttribute("hidden"));
        Assert.IsFalse(t.ToggleAttribute("hidden", false));
        Assert.IsFalse(t.HasAttribute("hidden"));
    }

    /// <summary>Set style adds edits and removes one declaration.</summary>
    [Test]
    public void SetStyleAddsEditsAndRemovesOneDeclaration()
    {
        var doc = Parse("<body><div id=t style='color: red; margin: 4px'></div></body>", out _);
        var t = ById(doc, "t");
        t.SetStyle("color", "blue");
        Assert.AreEqual("color: blue; margin: 4px", t.GetAttribute("style"));
        doc.ClearDirty();
        t.SetStyle("color", "blue");
        Assert.AreEqual(DirtyKind.None, doc.Dirty);
        t.SetStyle("padding", "2px");
        Assert.AreEqual("color: blue; margin: 4px; padding: 2px", t.GetAttribute("style"));
        t.SetStyle("margin", null);
        Assert.AreEqual("color: blue; padding: 2px", t.GetAttribute("style"));
        t.SetStyle("color", "");
        t.SetStyle("padding", null);
        Assert.IsFalse(t.HasAttribute("style"));
    }

    /// <summary>Set style keeps semicolon inside quotes and parens.</summary>
    [Test]
    public void SetStyleKeepsSemicolonInsideQuotesAndParens()
    {
        var doc = Parse("<body><div id=t style='background: url(\"a;b\"); content: \"x;y\"'></div></body>", out _);
        var t = ById(doc, "t");
        t.SetStyle("color", "green");
        string style = t.GetAttribute("style");
        StringAssert.Contains("url(\"a;b\")", style);
        StringAssert.Contains("content: \"x;y\"", style);
        StringAssert.Contains("color: green", style);
    }

    /// <summary>Attributes preserve insertion order.</summary>
    [Test]
    public void AttributesPreserveInsertionOrder()
    {
        var doc = Parse("<body><div id=t b='2' a='1' c='3'></div></body>", out _);
        var t = ById(doc, "t");
        var keys = new System.Collections.Generic.List<string>();
        foreach (var kv in t.Attributes) keys.Add(kv.Key);
        Assert.AreEqual(ExpectedAttributesPreserveInsertionOrder, keys.ToArray());
    }

    /// <summary>Attributes returns same view instance.</summary>
    [Test]
    public void AttributesReturnsSameViewInstance()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreSame(t.Attributes, t.Attributes);
    }

    /// <summary>Inner HTML diagnostics go to document bag.</summary>
    [Test]
    public void InnerHtmlDiagnosticsGoToDocumentBag()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        int before = doc.Diagnostics.Items.Count;
        t.InnerHtml = "<zzzzqq>x</zzzzqq>";
        Assert.Greater(doc.Diagnostics.Items.Count, before);
        bool found = false;
        for (int i = before; i < doc.Diagnostics.Items.Count; i++)
            if (doc.Diagnostics.Items[i].Code == "HTML004") found = true;
        Assert.IsTrue(found);
    }

    /// <summary>Inner HTML duplicate id against document warns.</summary>
    [Test]
    public void InnerHtmlDuplicateIdAgainstDocumentWarns()
    {
        var doc = Parse("<body><div id=existing></div><div id=host></div></body>", out _);
        var host = ById(doc, "host");
        int before = doc.Diagnostics.Items.Count;
        host.InnerHtml = "<span id=existing>x</span>";
        bool found = false;
        for (int i = before; i < doc.Diagnostics.Items.Count; i++)
            if (doc.Diagnostics.Items[i].Code == "HTML005") found = true;
        Assert.IsTrue(found);
    }

    /// <summary>Inner HTML duplicate id within fragment warns.</summary>
    [Test]
    public void InnerHtmlDuplicateIdWithinFragmentWarns()
    {
        var doc = Parse("<body><div id=host></div></body>", out _);
        var host = ById(doc, "host");
        int before = doc.Diagnostics.Items.Count;
        host.InnerHtml = "<span id=a>1</span><span id=a>2</span>";
        bool found = false;
        for (int i = before; i < doc.Diagnostics.Items.Count; i++)
            if (doc.Diagnostics.Items[i].Code == "HTML005") found = true;
        Assert.IsTrue(found);
    }

    /// <summary>Inner HTML replacing children does not report their ids.</summary>
    [Test]
    public void InnerHtmlReplacingChildrenDoesNotReportTheirIds()
    {
        var doc = Parse("<body><div id=host><span id=child>x</span></div></body>", out _);
        var host = ById(doc, "host");
        int before = doc.Diagnostics.Items.Count;
        host.InnerHtml = "<span id=child>new</span>";
        bool found = false;
        for (int i = before; i < doc.Diagnostics.Items.Count; i++)
            if (doc.Diagnostics.Items[i].Code == "HTML005") found = true;
        Assert.IsFalse(found);
    }

    /// <summary>An escaped quote does not end a string in a style attribute.</summary>
    [Test]
    public void AnEscapedQuoteDoesNotEndAStringInAStyleAttribute()
    {
        var doc = HtmlParser.Parse("<body><p id=a>x</p></body>", "t.html", new DiagnosticBag());
        var a = doc.GetElementById("a");
        a.SetAttribute("style", "font-family: \"a\\\";b\"; color: red");
        a.SetStyle("color", "blue");
        Assert.AreEqual("font-family: \"a\\\";b\"; color: blue", a.GetAttribute("style"));
    }

    /// <summary>Set style finds a property behind a comment.</summary>
    [Test]
    public void SetStyleFindsAPropertyBehindAComment()
    {
        var element = new Document().CreateElement("div");
        element.SetAttribute("style", "color: red; /* a; b: c */ width: 3px");
        element.SetStyle("width", null);
        StringAssert.DoesNotContain("3px", element.GetAttribute("style"));
        StringAssert.Contains("color: red", element.GetAttribute("style"));
    }
}
