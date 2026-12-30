using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Parser structure, implied closes, entities, quoting and raw text.</summary>
[TestFixture]
internal class HtmlParserTests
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

    /// <summary>Has code.</summary>
    private static bool HasCode(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++) if (bag.Items[i].Code == code) return true;
        return false;
    }

    /// <summary>Find code.</summary>
    private static Diagnostic FindCode(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++) if (bag.Items[i].Code == code) return bag.Items[i];
        return null;
    }

    /// <summary>Empty input still produces HTML head body.</summary>
    [Test]
    public void EmptyInputStillProducesHtmlHeadBody()
    {
        var doc = Parse("", out _);
        Assert.IsNotNull(doc.Root);
        Assert.AreEqual("html", doc.Root.TagName);
        Assert.IsNotNull(doc.Head);
        Assert.AreEqual("head", doc.Head.TagName);
        Assert.IsNotNull(doc.Body);
        Assert.AreEqual("body", doc.Body.TagName);
        Assert.AreEqual(2, ChildElements(doc.Root).Count);
    }

    /// <summary>Bare text gets wrapped in body.</summary>
    [Test]
    public void BareTextGetsWrappedInBody()
    {
        var doc = Parse("hello world", out _);
        Assert.AreEqual("hello world", doc.Body.TextContent.Trim());
    }

    /// <summary>Has child with tag.</summary>
    private static bool HasChildWithTag(Element parent, string tag)
    {
        foreach (var el in parent.ChildElements) if (el.TagName == tag) return true;
        return false;
    }

    /// <summary>Head only tags before body go to head.</summary>
    [Test]
    public void HeadOnlyTagsBeforeBodyGoToHead()
    {
        var doc = Parse("<title>Hi</title><meta charset='utf-8'><style>p{color:red}</style><p>body text</p>", out _);
        Assert.AreEqual("Hi", doc.Head.ChildElements.FirstTextOf("title"));
        Assert.IsTrue(HasChildWithTag(doc.Head, "meta"));
        Assert.IsTrue(HasChildWithTag(doc.Head, "style"));
        Assert.IsTrue(HasChildWithTag(doc.Body, "p"));
    }

    /// <summary>Doctype and comments are skipped.</summary>
    [Test]
    public void DoctypeAndCommentsAreSkipped()
    {
        var doc = Parse("<!DOCTYPE html><!-- a comment --><p id=t>ok</p>", out var bag);
        Assert.AreEqual("ok", ById(doc, "t").TextContent);
        Assert.IsFalse(HasCode(bag, "HTML001"));
    }

    /// <summary>Attribute quoting double single unquoted and boolean.</summary>
    [Test]
    public void AttributeQuotingDoubleSingleUnquotedAndBoolean()
    {
        var doc = Parse("<body><div id=t a=\"1\" b='2' c=3 disabled data-x></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreEqual("1", t.GetAttribute("a"));
        Assert.AreEqual("2", t.GetAttribute("b"));
        Assert.AreEqual("3", t.GetAttribute("c"));
        Assert.AreEqual("", t.GetAttribute("disabled"));
        Assert.AreEqual("", t.GetAttribute("data-x"));
    }

    /// <summary>Unquoted attribute value slashes are part of value.</summary>
    [Test]
    public void UnquotedAttributeValueSlashesArePartOfValue()
    {
        var doc = Parse("<body><img id=i src=img/a.png><a id=l href=/x/y>go</a><br id=b class=a/></body>", out _);
        Assert.AreEqual("img/a.png", ById(doc, "i").GetAttribute("src"));
        Assert.AreEqual("/x/y", ById(doc, "l").GetAttribute("href"));
        Assert.AreEqual("a/", ById(doc, "b").GetAttribute("class"));
    }

    /// <summary>Repeated attribute first one wins.</summary>
    [Test]
    public void RepeatedAttributeFirstOneWins()
    {
        var doc = Parse("<body><div id=t title='first' title='second' data-x=1 data-x=2></div></body>", out _);
        var t = ById(doc, "t");
        Assert.AreEqual("first", t.GetAttribute("title"));
        Assert.AreEqual("1", t.GetAttribute("data-x"));
    }

    /// <summary>Hr closes open paragraph.</summary>
    [Test]
    public void HrClosesOpenParagraph()
    {
        var doc = Parse("<body><p id=t>para<hr><p id=u>next</p></body>", out _);
        var p = ById(doc, "t");
        Assert.AreEqual("para", p.TextContent);
        Assert.AreSame(doc.Body, ById(doc, "u").Parent);
        bool hrInP = false;
        foreach (var c in p.ChildElements) if (c.TagName == "hr") hrInP = true;
        Assert.IsFalse(hrInP, "hr must not be inside the closed p");
    }

    /// <summary>Entities named decimal and hex.</summary>
    [Test]
    public void EntitiesNamedDecimalAndHex()
    {
        var doc = Parse("<body><p id=t>&amp; &lt; &gt; &quot; &apos; &nbsp; &middot; &hellip; &mdash; &ndash; &copy; &reg; &trade; &times; &larr; &rarr; &uarr; &darr; &laquo; &raquo; &bull; &deg; &#65; &#x42;</p></body>", out _);
        string text = ById(doc, "t").TextContent;
        StringAssert.Contains("&", text);
        StringAssert.Contains("<", text);
        StringAssert.Contains(">", text);
        StringAssert.Contains("\"", text);
        StringAssert.Contains("'", text);
        StringAssert.Contains("\u00A0", text);
        StringAssert.Contains("\u00B7", text);
        StringAssert.Contains("\u2026", text);
        StringAssert.Contains("\u2014", text);
        StringAssert.Contains("\u2013", text);
        StringAssert.Contains("\u00A9", text);
        StringAssert.Contains("\u00AE", text);
        StringAssert.Contains("\u2122", text);
        StringAssert.Contains("\u00D7", text);
        StringAssert.Contains("\u2190", text);
        StringAssert.Contains("\u2192", text);
        StringAssert.Contains("\u2191", text);
        StringAssert.Contains("\u2193", text);
        StringAssert.Contains("\u00AB", text);
        StringAssert.Contains("\u00BB", text);
        StringAssert.Contains("\u2022", text);
        StringAssert.Contains("\u00B0", text);
        StringAssert.Contains("A", text);
        StringAssert.Contains("B", text);
    }

    /// <summary>Entities in attribute values.</summary>
    [Test]
    public void EntitiesInAttributeValues()
    {
        var doc = Parse("<body><div id=t title='a &amp; b &#65;'></div></body>", out _);
        Assert.AreEqual("a & b A", ById(doc, "t").GetAttribute("title"));
    }

    /// <summary>Void elements do not swallow siblings.</summary>
    [Test]
    public void VoidElementsDoNotSwallowSiblings()
    {
        var doc = Parse("<body><br><img src='x.png'><hr><p id=t>after</p></body>", out _);
        Assert.IsNotNull(ById(doc, "t"));
        var counts = new Dictionary<string, int>();
        foreach (var el in doc.AllElements()) counts[el.TagName] = counts.GetValueOrDefault(el.TagName) + 1;
        Assert.IsTrue(counts.TryGetValue("br", out int brCount) && brCount == 1);
        Assert.IsTrue(counts.TryGetValue("img", out int imgCount) && imgCount == 1);
    }

    /// <summary>Implied close li closes li.</summary>
    [Test]
    public void ImpliedCloseLiClosesLi()
    {
        var doc = Parse("<body><ul id=l><li>one<li>two<li>three</ul></body>", out _);
        var items = ChildElements(ById(doc, "l"));
        Assert.AreEqual(3, items.Count);
        Assert.AreEqual("one", items[0].TextContent);
        Assert.AreEqual("two", items[1].TextContent);
        Assert.AreEqual("three", items[2].TextContent);
    }

    /// <summary>Implied close nested lists.</summary>
    [Test]
    public void ImpliedCloseNestedLists()
    {
        var doc = Parse("<body><ul id=outer><li id=a>one<ul id=inner><li id=b>two</ul><li id=c>three</ul></body>", out _);
        var outerItems = ChildElements(ById(doc, "outer"));
        Assert.AreEqual(2, outerItems.Count);
        Assert.AreEqual("c", outerItems[1].Id);
        var innerItems = ChildElements(ById(doc, "inner"));
        Assert.AreEqual(1, innerItems.Count);
        Assert.AreEqual("b", innerItems[0].Id);
    }

    /// <summary>Implied close block closes p.</summary>
    [Test]
    public void ImpliedCloseBlockClosesP()
    {
        var doc = Parse("<body><p id=t>para<div id=d>block</div></body>", out _);
        var p = ById(doc, "t");
        Assert.AreEqual("para", p.TextContent);
        Assert.AreEqual(0, ChildElements(p).Count);
        Assert.AreSame(doc.Body, ById(doc, "d").Parent);
    }

    /// <summary>Implied close option closes option.</summary>
    [Test]
    public void ImpliedCloseOptionClosesOption()
    {
        var doc = Parse("<body><select id=s><option>one<option>two</select></body>", out _);
        var opts = ChildElements(ById(doc, "s"));
        Assert.AreEqual(2, opts.Count);
        Assert.AreEqual("one", opts[0].TextContent);
    }

    /// <summary>Raw text style keeps angle brackets as text.</summary>
    [Test]
    public void RawTextStyleKeepsAngleBracketsAsText()
    {
        var doc = Parse("<head><style id=st>a > b { color: red; }</style></head>", out _);
        var st = ById(doc, "st");
        Assert.AreEqual("a > b { color: red; }", st.TextContent);
    }

    /// <summary>Raw text script keeps content as text but ignored.</summary>
    [Test]
    public void RawTextScriptKeepsContentAsTextButIgnored()
    {
        var doc = Parse("<body><script id=sc>if (a < b) { go(); }</script><p id=t>after</p></body>", out var bag);
        Assert.AreEqual("if (a < b) { go(); }", ById(doc, "sc").TextContent);
        Assert.AreEqual("after", ById(doc, "t").TextContent);
        Assert.IsTrue(HasCode(bag, "HTML006"));
    }

    /// <summary>Whitespace in HTML head dropped but kept elsewhere.</summary>
    [Test]
    public void WhitespaceInHtmlHeadDroppedButKeptElsewhere()
    {
        var doc = Parse("<html>\n<head>\n<title>t</title>\n</head>\n<body><p id=p>  spaced  </p></body></html>", out _);
        foreach (var child in doc.Root.Children)
            Assert.IsFalse(child is TextNode, "whitespace-only text in html must be dropped");
        foreach (var child in doc.Head.Children)
            Assert.IsFalse(child is TextNode && string.IsNullOrWhiteSpace(((TextNode)child).Data), "whitespace-only text in head must be dropped");
        Assert.AreEqual("  spaced  ", ById(doc, "p").TextContent);
    }

    /// <summary>Source line is one based.</summary>
    [Test]
    public void SourceLineIsOneBased()
    {
        var doc = Parse("<body>\n\n<p id=t>x</p>\n</body>", out _);
        Assert.AreEqual(3, ById(doc, "t").SourceLine);
    }

    /// <summary>Inner HTML set and get round trips.</summary>
    [Test]
    public void InnerHtmlSetAndGetRoundTrips()
    {
        var doc = Parse("<body><div id=t></div></body>", out _);
        var t = ById(doc, "t");
        t.InnerHtml = "<span class=x>hi</span> &amp; bye";
        Assert.AreEqual(1, ChildElements(t).Count);
        Assert.AreEqual("hi", ChildElements(t)[0].TextContent);
        StringAssert.Contains("<span", t.InnerHtml);
        StringAssert.Contains("hi", t.InnerHtml);
        StringAssert.Contains("&amp;", t.InnerHtml);
    }

    /// <summary>Inner HTML set replaces children and dirties.</summary>
    [Test]
    public void InnerHtmlSetReplacesChildrenAndDirties()
    {
        var doc = Parse("<body><div id=t><b>old</b></div></body>", out _);
        var t = ById(doc, "t");
        doc.ClearDirty();
        t.InnerHtml = "<i>new</i>";
        Assert.IsTrue((doc.Dirty & DirtyKind.Structure) != 0);
        Assert.AreEqual("new", t.TextContent);
    }

    /// <summary>Parse fragment returns detached nodes owned by document.</summary>
    [Test]
    public void ParseFragmentReturnsDetachedNodesOwnedByDocument()
    {
        var doc = Parse("<body><p>x</p></body>", out _);
        var bag = new DiagnosticBag();
        var nodes = HtmlParser.ParseFragment("<b>frag</b>text", doc, "frag", bag);
        Assert.AreEqual(2, nodes.Count);
        Assert.IsNull(((Element)nodes[0]).Parent);
        Assert.AreSame(doc, ((Element)nodes[0]).OwnerDocument);
    }
}

/// <summary>Small helpers for element searches in parser tests.</summary>
internal static class ParserTestHelpers
{
    /// <summary>First text of.</summary>
    internal static string FirstTextOf(this IEnumerable<Element> elements, string tag)
    {
        foreach (var el in elements) if (el.TagName == tag) return el.TextContent;
        return null;
    }
}
