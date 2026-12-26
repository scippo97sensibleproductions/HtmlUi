using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Selectors;

/// <summary>Selector matching over a real parsed tree: every type, combinator and pseudo-class.</summary>
[TestFixture]
public class SelectorMatcherTests
{
    /// <summary>Parses a body fragment into a document.</summary>
    private static Document Doc(string innerHtml)
    {
        var bag = new DiagnosticBag();
        return HtmlParser.Parse("<html><head></head><body>" + innerHtml + "</body></html>", "t.html", bag);
    }

    /// <summary>Parses a selector that must be clean.</summary>
    private static SelectorList Sel(string selector)
    {
        var bag = new DiagnosticBag();
        var list = SelectorParser.Parse(selector, "t.css", 1, bag);
        Assert.AreEqual(0, bag.Items.Count, "selector should parse cleanly: " + selector);
        return list;
    }

    /// <summary>Element by id.</summary>
    private static Element ById(Document doc, string id) => doc.GetElementById(id);

    /// <summary>Shorthand: does the selector match the element?</summary>
    private static bool M(string selector, Element el) => Sel(selector).Matches(el);

    private const string Tree =
        "<div id=\"root\"><section id=\"mid\"><p id=\"deep\" class=\"deep\">x</p></section>" +
        "<p id=\"direct\" class=\"direct\">y</p><span id=\"after\">z</span></div>";

    /// <summary>Type universal class id.</summary>
    [Test]
    public void Type_Universal_Class_Id()
    {
        var doc = Doc("<div id=\"main\" class=\"card big\"></div>");
        var div = ById(doc, "main");
        Assert.IsTrue(M("div", div));
        Assert.IsTrue(M("DIV", div));
        Assert.IsFalse(M("span", div));
        Assert.IsTrue(M("*", div));
        Assert.IsTrue(M(".card", div));
        Assert.IsTrue(M(".big", div));
        Assert.IsFalse(M(".small", div));
        Assert.IsTrue(M("#main", div));
        Assert.IsFalse(M("#other", div));
        Assert.IsTrue(M("div.card#main", div));
        Assert.IsFalse(M("div.card#nope", div));
    }

    /// <summary>Attribute operators.</summary>
    [Test]
    public void AttributeOperators()
    {
        var doc = Doc("<a id=\"a\" href=\"next-page.html\" rel=\"nofollow noopener\" lang=\"en-US\" data-x=\"Hello\">t</a>");
        var a = ById(doc, "a");
        Assert.IsTrue(M("[href]", a));
        Assert.IsFalse(M("[missing]", a));
        Assert.IsTrue(M("[href=\"next-page.html\"]", a));
        Assert.IsFalse(M("[href=\"other.html\"]", a));
        Assert.IsTrue(M("[rel~=noopener]", a));
        Assert.IsFalse(M("[rel~=external]", a));
        Assert.IsTrue(M("[lang|=en]", a));
        Assert.IsFalse(M("[lang|=fr]", a));
        Assert.IsTrue(M("[href^=next]", a));
        Assert.IsTrue(M("[href$='.html']", a));
        Assert.IsTrue(M("[href*=page]", a));
        Assert.IsFalse(M("[data-x=hello]", a));
        Assert.IsTrue(M("[data-x=hello i]", a));
        Assert.IsTrue(M("[data-x=\"Hello\"]", a));
        Assert.IsTrue(M("[href$=\"HTML\" i]", a));
        Assert.IsFalse(M("[href$=\"HTML\"]", a));
    }

    /// <summary>Attribute empty value matches nothing for substring ops.</summary>
    [Test]
    public void AttributeEmptyValue_MatchesNothingForSubstringOps()
    {
        var doc = Doc("<div id=\"d\" data-x=\"abc\"></div>");
        var d = ById(doc, "d");
        Assert.IsFalse(M("[data-x^=\"\"]", d));
        Assert.IsFalse(M("[data-x$=\"\"]", d));
        Assert.IsFalse(M("[data-x*=\"\"]", d));
        Assert.IsFalse(M("[data-x~=\"\"]", d));
    }

    /// <summary>Combinators descendant child adjacent sibling.</summary>
    [Test]
    public void Combinators_DescendantChildAdjacentSibling()
    {
        var doc = Doc(Tree);
        var deep = ById(doc, "deep");
        var direct = ById(doc, "direct");
        var after = ById(doc, "after");
        Assert.IsTrue(M("div p", deep));
        Assert.IsTrue(M("div > p", direct));
        Assert.IsFalse(M("div > p", deep));
        Assert.IsTrue(M("div > section > p", deep));
        Assert.IsTrue(M("section p", deep));
        Assert.IsFalse(M("p div", deep));
        Assert.IsTrue(M("p + span", after));
        Assert.IsFalse(M("p + p", after));
        Assert.IsTrue(M("section ~ span", after));
        Assert.IsTrue(M("section + p", direct));
        Assert.IsFalse(M("section + p", deep));
        Assert.IsTrue(M("div > section + p + span", after));
        Assert.IsTrue(M("#root p", deep));
        Assert.IsTrue(M("#root > span", after));
    }

    /// <summary>Selector list matches any item.</summary>
    [Test]
    public void SelectorList_MatchesAnyItem()
    {
        var doc = Doc("<em id=\"e\">x</em>");
        var em = ById(doc, "e");
        Assert.IsTrue(M("div, em, a", em));
        Assert.IsFalse(M("div, a", em));
    }

    /// <summary>State pseudos read element state.</summary>
    [Test]
    public void StatePseudos_ReadElementState()
    {
        var doc = Doc("<button id=\"b\">x</button>");
        var btn = ById(doc, "b");
        Assert.IsFalse(M(":hover", btn));
        btn.State = ElementState.Hover;
        Assert.IsTrue(M(":hover", btn));
        Assert.IsTrue(M("button:hover", btn));
        btn.State = ElementState.Active;
        Assert.IsTrue(M(":active", btn));
        Assert.IsFalse(M(":hover", btn));
        btn.State = ElementState.Focus;
        Assert.IsTrue(M(":focus", btn));
        Assert.IsFalse(M(":focus-visible", btn));
        btn.State = ElementState.FocusVisible;
        Assert.IsTrue(M(":focus-visible", btn));
        Assert.IsFalse(M(":focus", btn));
        btn.State = ElementState.Focus | ElementState.FocusVisible;
        Assert.IsTrue(M(":focus", btn));
        Assert.IsTrue(M(":focus-visible", btn));
        btn.State = ElementState.Disabled;
        Assert.IsTrue(M(":disabled", btn));
        Assert.IsFalse(M(":enabled", btn));
        btn.State = ElementState.Checked;
        Assert.IsTrue(M(":checked", btn));
        Assert.IsTrue(M(":enabled", btn));
        Assert.IsFalse(M(":disabled", btn));
    }

    /// <summary>Enabled disabled only form controls.</summary>
    [Test]
    public void EnabledDisabled_OnlyFormControls()
    {
        var doc = Doc("<div id=\"d\"></div><button id=\"b\"></button>");
        Assert.IsFalse(M(":enabled", ById(doc, "d")));
        Assert.IsFalse(M(":disabled", ById(doc, "d")));
        Assert.IsTrue(M(":enabled", ById(doc, "b")));
    }

    /// <summary>Structural pseudos.</summary>
    [Test]
    public void StructuralPseudos()
    {
        var doc = Doc("<ul id=\"u\"><li id=\"l1\">1</li><li id=\"l2\">2</li><li id=\"l3\">3</li></ul>");
        var l1 = ById(doc, "l1");
        var l2 = ById(doc, "l2");
        var l3 = ById(doc, "l3");
        Assert.IsTrue(M(":first-child", l1));
        Assert.IsFalse(M(":first-child", l2));
        Assert.IsTrue(M(":last-child", l3));
        Assert.IsFalse(M(":last-child", l2));
        Assert.IsFalse(M(":only-child", l1));
        Assert.IsTrue(M(":first-of-type", l1));
        Assert.IsFalse(M(":first-of-type", l2));
        Assert.IsTrue(M(":last-of-type", l3));
        Assert.IsFalse(M(":last-of-type", l2));
        Assert.IsFalse(M(":only-of-type", l1));
        var solo = Doc("<div id=\"wrap\"><span id=\"only\"></span></div>");
        Assert.IsTrue(M(":only-child", ById(solo, "only")));
        Assert.IsTrue(M(":only-of-type", ById(solo, "only")));
    }

    /// <summary>Nth child formulas.</summary>
    [Test]
    public void NthChildFormulas()
    {
        var doc = Doc("<ul><li>1</li><li>2</li><li>3</li><li>4</li><li>5</li><li>6</li></ul>");
        var items = new List<Element>();
        foreach (var el in doc.QuerySelectorAll("li")) items.Add(el);
        Assert.AreEqual(6, items.Count);
        Assert.IsTrue(M(":nth-child(2n+1)", items[0]));
        Assert.IsFalse(M(":nth-child(2n+1)", items[1]));
        Assert.IsTrue(M(":nth-child(2n+1)", items[2]));
        Assert.IsTrue(M(":nth-child(odd)", items[4]));
        Assert.IsTrue(M(":nth-child(even)", items[1]));
        Assert.IsTrue(M(":nth-child(2n)", items[3]));
        Assert.IsTrue(M(":nth-child(-n+3)", items[0]));
        Assert.IsTrue(M(":nth-child(-n+3)", items[2]));
        Assert.IsFalse(M(":nth-child(-n+3)", items[3]));
        Assert.IsTrue(M(":nth-child(4)", items[3]));
        Assert.IsFalse(M(":nth-child(4)", items[2]));
        Assert.IsTrue(M(":nth-child(n)", items[5]));
        Assert.IsTrue(M(":nth-child(3n-1)", items[1]));
        Assert.IsFalse(M(":nth-child(3n-1)", items[0]));
        Assert.IsTrue(M(":nth-last-child(1)", items[5]));
        Assert.IsTrue(M(":nth-last-child(2n)", items[4]));
        Assert.IsFalse(M(":nth-last-child(2n)", items[5]));
        Assert.IsTrue(M(":nth-child(2n + 1)", items[0]));
        Assert.IsTrue(M(":nth-child(2n - 1)", items[0]));
        Assert.IsFalse(M(":nth-child(2n - 1)", items[1]));
    }

    /// <summary>Nth of type ignores other tags.</summary>
    [Test]
    public void NthOfTypeIgnoresOtherTags()
    {
        var doc = Doc("<div><span></span><p id=\"p1\"></p><span></span><p id=\"p2\"></p></div>");
        var p1 = ById(doc, "p1");
        var p2 = ById(doc, "p2");
        Assert.IsTrue(M("p:nth-of-type(2)", p2));
        Assert.IsTrue(M("p:nth-of-type(1)", p1));
        Assert.IsFalse(M("p:nth-child(2)", p2));
        Assert.IsTrue(M("p:nth-last-of-type(1)", p2));
        Assert.IsTrue(M("p:nth-last-of-type(2)", p1));
    }

    /// <summary>Empty root link visited removed.</summary>
    [Test]
    public void EmptyRootLinkVisitedRemoved()
    {
        var doc = Doc("<a id=\"a\" href=\"x.html\">t</a><div id=\"empty\"></div><div id=\"full\"><span></span></div>");
        Assert.IsTrue(M(":link", ById(doc, "a")));
        Assert.IsTrue(M(":empty", ById(doc, "empty")));
        Assert.IsFalse(M(":empty", ById(doc, "full")));
        Assert.IsTrue(M(":root", doc.Root));
        Assert.IsFalse(M(":root", ById(doc, "full")));
    }

    /// <summary>Removed pseudos are unknown.</summary>
    [Test]
    public void RemovedPseudos_AreUnknown()
    {
        foreach (var sel in new[] { ":visited", ":lang(en)", ":dir(ltr)" })
        {
            var bag = new DiagnosticBag();
            var list = SelectorParser.Parse(sel, "t.css", 1, bag);
            Assert.AreEqual(0, list.Items.Count, sel);
        }
    }

    /// <summary>Is not where.</summary>
    [Test]
    public void IsNotWhere()
    {
        var doc = Doc("<div id=\"d\" class=\"card\"></div><div id=\"h\" class=\"card hidden\"></div>");
        var d = ById(doc, "d");
        var h = ById(doc, "h");
        Assert.IsTrue(M(":is(div, span)", d));
        Assert.IsTrue(M(":is(span, .card)", d));
        Assert.IsFalse(M(":is(span, em)", d));
        Assert.IsTrue(M(":not(span)", d));
        Assert.IsFalse(M(":not(div)", d));
        Assert.IsFalse(M(":not(.card)", d));
        Assert.IsTrue(M(":not(.other)", d));
        Assert.IsTrue(M(":where(div)", d));
        Assert.IsFalse(M(":where(span)", d));
        Assert.IsTrue(M("div:not(.hidden)", d));
        Assert.IsFalse(M("div:not(.card)", d));
        Assert.IsFalse(M("div:not(.hidden)", h));
    }

    /// <summary>Has descendant and child.</summary>
    [Test]
    public void HasDescendantAndChild()
    {
        var doc = Doc("<div id=\"row\" class=\"row\"><span id=\"t\" class=\"target\">x</span></div>");
        var row = ById(doc, "row");
        var t = ById(doc, "t");
        Assert.IsTrue(M(".row:has(.target)", row));
        Assert.IsTrue(M(".row:has(> .target)", row));
        Assert.IsFalse(M(".row:has(.missing)", row));
        Assert.IsFalse(M(":has(.target)", t));
        Assert.IsFalse(M(".row:not(:has(.target))", row));
        Assert.IsTrue(M(".row:not(:has(.missing))", row));
        Assert.IsTrue(M(":is(:has(.target), .missing)", row));
        var deep = Doc("<div id=\"w\"><div><span id=\"dp\" class=\"deep\"></span></div></div>");
        Assert.IsTrue(M("div:has(.deep)", ById(deep, "w")));
        Assert.IsFalse(M("div:has(> .deep)", ById(deep, "w")));
    }

    /// <summary>Has adjacent and sibling.</summary>
    [Test]
    public void HasAdjacentAndSibling()
    {
        var doc = Doc("<div><h2 id=\"h\">t</h2><p id=\"p1\">a</p><p id=\"p2\">b</p></div>");
        var h = ById(doc, "h");
        var p1 = ById(doc, "p1");
        var p2 = ById(doc, "p2");
        Assert.IsTrue(M("h2:has(+ p)", h));
        Assert.IsFalse(M("h2:has(+ p)", p1));
        Assert.IsTrue(M("h2:has(~ p)", h));
        Assert.IsFalse(M("p:has(~ h2)", p1));
        Assert.IsTrue(M(":has(+ p)", h));
        Assert.IsFalse(M(":has(+ p)", p2));
    }

    /// <summary>Has chain with combinators inside.</summary>
    [Test]
    public void HasChainWithCombinatorsInside()
    {
        var doc = Doc("<div id=\"o\" class=\"outer\"><section><span id=\"on\" class=\"on\"></span></section></div>");
        var outer = ById(doc, "o");
        Assert.IsTrue(M(".outer:has(section .on)", outer));
        Assert.IsFalse(M(".outer:has(section > .off)", outer));
        Assert.IsTrue(M(".outer:has(> section .on)", outer));
    }

    /// <summary>Pseudo elements are exposed per item.</summary>
    [Test]
    public void PseudoElements_AreExposedPerItem()
    {
        var doc = Doc("<p id=\"p\">x</p>");
        var list = Sel("p::before, p::after, p");
        Assert.AreEqual(3, list.Items.Count);
        Assert.AreEqual(PseudoElement.Before, list.Items[0].PseudoElement);
        Assert.AreEqual(PseudoElement.After, list.Items[1].PseudoElement);
        Assert.AreEqual(PseudoElement.None, list.Items[2].PseudoElement);
        Assert.IsTrue(list.Items[0].Matches(ById(doc, "p")));
    }

    /// <summary>Has has is known.</summary>
    [Test]
    public void HasHasIsKnown()
    {
        Assert.IsTrue(Sel(".row:has(.t)").HasHas);
        Assert.IsFalse(Sel(".row").HasHas);
    }

    /// <summary>Grammar row has hover not hover table case.</summary>
    [Test]
    public void Grammar_RowHasHoverNotHover_TableCase()
    {
        var doc = Doc("<div id=\"row\" class=\"row\"><span id=\"t\" class=\"t\"><span id=\"on\" class=\"on\">x</span></span></div>");
        var t = ById(doc, "t");
        var on = ById(doc, "on");
        t.State = ElementState.Hover;
        Assert.IsTrue(M(".row:has(.t:hover) .on:not(:hover)", on));
        on.State = ElementState.Hover;
        Assert.IsFalse(M(".row:has(.t:hover) .on:not(:hover)", on));
        on.State = ElementState.None;
        t.State = ElementState.None;
        Assert.IsFalse(M(".row:has(.t:hover) .on:not(:hover)", on));
    }

    /// <summary>Combinator chain long.</summary>
    [Test]
    public void CombinatorChain_Long()
    {
        var doc = Doc("<div id=\"a\"><section><ul><li id=\"li\">x</li></ul></section></div>");
        var li = ById(doc, "li");
        Assert.IsTrue(M("#a section > ul li", li));
        Assert.IsTrue(M("div > section > ul > li", li));
        Assert.IsFalse(M("div > ul > li", li));
        Assert.IsTrue(M("ul li:first-child", li));
    }

    /// <summary>Unicode escapes in identifiers.</summary>
    [Test]
    public void UnicodeEscapesInIdentifiers()
    {
        var doc = Doc("<div id=\"d\" class=\"x\"></div>");
        var d = ById(doc, "d");
        Assert.IsTrue(M("\\64 iv", d));
        Assert.IsTrue(M("div", d));
        var bag = new DiagnosticBag();
        var list = SelectorParser.Parse(":not(\\110000)", "t.css", 1, bag);
        Assert.AreEqual(1, list.Items.Count);
    }

    /// <summary>Matching allocates nothing.</summary>
    [Test]
    public void MatchingAllocatesNothing()
    {
        var doc = Doc(Tree);
        var list = Sel("#root div > section p.deep");
        var el = ById(doc, "deep");
        for (int i = 0; i < 100; i++) list.Matches(el);
        long before = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) list.Matches(el);
        long after = System.GC.GetAllocatedBytesForCurrentThread();
        Assert.AreEqual(before, after);
    }

    /// <summary>Deep backtracking stays fast.</summary>
    [Test]
    public void DeepBacktracking_StaysFast()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("<div>");
        for (int i = 0; i < 499; i++) sb.Append("<div>");
        sb.Append("</div>");
        for (int i = 0; i < 499; i++) sb.Append("</div>");
        var doc = Doc(sb.ToString());
        var selector = ".none " + string.Join(" ", System.Linq.Enumerable.Repeat("div", 24));
        var list = SelectorParser.Parse(selector, "t.css", 1, new DiagnosticBag());
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var el in doc.QuerySelectorAll("*")) list.Matches(el);
        sw.Stop();
        Assert.Less(sw.ElapsedMilliseconds, 200);
    }

    /// <summary>DOM queries tree order and invalid.</summary>
    [Test]
    public void DomQueries_TreeOrderAndInvalid()
    {
        var doc = Doc(Tree);
        var all = new System.Collections.Generic.List<Element>();
        foreach (var e in doc.QuerySelectorAll("div, p, span")) all.Add(e);
        Assert.AreEqual("root,deep,direct,after", string.Join(",", all.ConvertAll(e => e.Id)));
        Assert.AreSame(ById(doc, "root"), doc.QuerySelector("div"));
        Assert.Throws<System.ArgumentException>(() => doc.QuerySelector("div >>"));
        Assert.Throws<System.ArgumentException>(() => doc.QuerySelectorAll("div >>"));
        var rootEl = doc.Root;
        Assert.IsNull(rootEl.QuerySelector("html"));
        Assert.IsNotNull(rootEl.QuerySelector("body"));
    }
}
