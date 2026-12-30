using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Selectors;

/// <summary>Compares the matcher with a reference that tries every combination, on random trees and selectors.</summary>
[TestFixture]
internal class RandomMatcherTests
{
    private static readonly string[] Compounds = ["a", "b", ".x", ".y", "*"];
    private static readonly string[] Links = [" ", " > ", " + ", " ~ "];

    /// <summary>Selectors match like the reference.</summary>
    [Test]
    public void SelectorsMatchLikeTheReference()
    {
        var random = new SeededRandom(20261223);
        int matches = 0;
        for (int trial = 0; trial < 3000; trial++)
        {
            if (trial % 100 == 0) elements = RandomTree(random);
            var (parts, links) = RandomChain(random, 2 + random.Next(4));
            var element = elements[random.Next(elements.Count)];
            string text = Join(parts, links, 0);
            bool expected = Reference(parts, links, parts.Length - 1, element, null);
            Assert.AreEqual(expected, Parse(text).Matches(element), $"{text} (trial {trial})");
            if (expected) matches++;
        }
        Assert.Greater(matches, 150, "too few positive cases to prove anything");
    }

    /// <summary>Has matches like the reference.</summary>
    [Test]
    public void HasMatchesLikeTheReference()
    {
        var random = new SeededRandom(777);
        int matches = 0;
        for (int trial = 0; trial < 1000; trial++)
        {
            if (trial % 50 == 0) elements = RandomTree(random);
            var (parts, links) = RandomChain(random, 2 + random.Next(3));
            parts[0] = ":scope";
            var scope = elements[random.Next(elements.Count)];
            string text = "*:has(" + links[1].TrimStart() + parts[1] + Join(parts, links, 2) + ")";
            bool expected = elements.Any(e => Reference(parts, links, parts.Length - 1, e, scope));
            Assert.AreEqual(expected, Parse(text).Matches(scope), $"{text} (trial {trial})");
            if (expected) matches++;
        }
        Assert.Greater(matches, 100, "too few positive cases to prove anything");
    }

    /// <summary>Queries agree with single tests.</summary>
    [TestCase(":nth-child(2n+1)")]
    [TestCase(":nth-last-child(3n+2)")]
    [TestCase(":nth-of-type(2n)")]
    [TestCase(":nth-last-of-type(-n+2)")]
    public void QueriesAgreeWithSingleTests(string selector)
    {
        elements = RandomTree(new SeededRandom(5));
        var list = Parse(selector);
        // Both forms in one list share the query's position cache.
        CollectionAssert.AreEqual(
            elements[0].OwnerDocument.QuerySelectorAll("*").Where(list.Matches),
            elements[0].OwnerDocument.QuerySelectorAll(selector + ":nth-child(n):nth-of-type(n)"));
    }

    /// <summary>Failing deep has stays fast.</summary>
    [Test]
    public void FailingDeepHasStaysFast()
    {
        var html = string.Concat(Enumerable.Repeat("<div>", 200)) + string.Concat(Enumerable.Repeat("</div>", 200));
        var document = HtmlParser.Parse(html, "t.html", new DiagnosticBag());
        const string Selector = "div:has(div div div div div div div p)";
        _ = document.QuerySelectorAll(Selector).Count;
        var watch = Stopwatch.StartNew();
        Assert.AreEqual(0, document.QuerySelectorAll(Selector).Count);
        Assert.Less(watch.ElapsedMilliseconds, 200);
        Assert.AreEqual(192, document.QuerySelectorAll("div:has(div div div div div div div div)").Count);
    }

    /// <summary>Nth over many siblings stays fast.</summary>
    [Test]
    public void NthOverManySiblingsStaysFast()
    {
        var html = new StringBuilder("<ul>").Insert(4, "<li>x</li>", 5000).Append("</ul>");
        var document = HtmlParser.Parse(html.ToString(), "t.html", new DiagnosticBag());
        var watch = Stopwatch.StartNew();
        Assert.AreEqual(2500, document.QuerySelectorAll("li:nth-child(2n+1)").Count);
        Assert.Less(watch.ElapsedMilliseconds, 200);
    }

    private List<Element> elements;

    /// <summary>Parses a selector that must be clean.</summary>
    private static SelectorList Parse(string selector)
    {
        var bag = new DiagnosticBag();
        var list = SelectorParser.Parse(selector, "t.css", 1, bag);
        Assert.AreEqual(0, bag.Items.Count, selector);
        return list;
    }

    /// <summary>Random a/b tree with x/y classes; returns all elements.</summary>
    private static List<Element> RandomTree(SeededRandom random)
    {
        var document = HtmlParser.Parse("", "t.html", new DiagnosticBag());
        var all = new List<Element>();
        for (int i = 0; i < 40; i++)
        {
            var element = document.CreateElement(random.Next(2) == 0 ? "a" : "b");
            if (random.Next(2) == 0) element.ClassList.Add(random.Next(2) == 0 ? "x" : "y");
            (i == 0 || random.Next(4) == 0 ? document.Body : all[random.Next(all.Count)]).AppendChild(element);
            all.Add(element);
        }
        return all;
    }

    /// <summary>Random compound/combinator chain of a length.</summary>
    private static (string[] Parts, string[] Links) RandomChain(SeededRandom random, int length)
        => ([.. Enumerable.Range(0, length).Select(_ => Compounds[random.Next(Compounds.Length)])],
            [.. Enumerable.Range(0, length).Select(_ => Links[random.Next(Links.Length)])]);

    /// <summary>Joins a chain back into selector text from an index.</summary>
    private static string Join(string[] parts, string[] links, int from)
        => string.Concat(Enumerable.Range(from, parts.Length - from).Select(i => (i == 0 ? "" : links[i]) + parts[i]));

    /// <summary>Reference matcher: naive recursive check the real matcher must agree with.</summary>
    private static bool Reference(string[] parts, string[] links, int index, Element element, Element scope)
    {
        if (element == null || !Holds(parts[index], element, scope)) return false;
        if (index == 0) return true;
        return links[index] switch
        {
            " > " => Reference(parts, links, index - 1, element.ParentElement, scope),
            " + " => Reference(parts, links, index - 1, element.PreviousElementSibling, scope),
            " ~ " => Chain(element, e => e.PreviousElementSibling).Any(e => Reference(parts, links, index - 1, e, scope)),
            _ => Chain(element, e => e.ParentElement).Any(e => Reference(parts, links, index - 1, e, scope)),
        };
    }

    private static bool Holds(string part, Element element, Element scope) => part switch
    {
        "*" => true,
        ":scope" => element == scope,
        ['.', ..] => element.ClassList.Contains(part[1..]),
        _ => element.TagName == part,
    };

    /// <summary>Ancestor/sibling chain by repeated stepping.</summary>
    private static IEnumerable<Element> Chain(Element from, Func<Element, Element> step)
    {
        for (var e = step(from); e != null; e = step(e)) yield return e;
    }
}
