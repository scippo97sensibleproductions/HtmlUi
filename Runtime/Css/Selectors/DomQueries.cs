#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>Selector queries over the DOM, exposed as extensions so call sites read like the web platform.</summary>
public static class DomQueries
{
    /// <summary>First document descendant matching the selector, or null.</summary>
    public static Element? QuerySelector(this Document document, string selector)
    {
        if (document == null) return null;
        return First(PageElements(document), selector);
    }

    /// <summary>All document descendants matching the selector, in tree order.</summary>
    public static IReadOnlyList<Element> QuerySelectorAll(this Document document, string selector)
    {
        var results = new List<Element>();
        if (document == null) return results;
        Collect(PageElements(document), selector, results);
        return results;
    }

    /// <summary>First element descendant matching the selector, or null.</summary>
    public static Element? QuerySelector(this Element element, string selector)
        => element == null ? null : First(element.Subtree().Skip(1), selector);

    /// <summary>All element descendants matching the selector, in tree order.</summary>
    public static IReadOnlyList<Element> QuerySelectorAll(this Element element, string selector)
    {
        var results = new List<Element>();
        if (element != null) Collect(element.Subtree().Skip(1), selector, results);
        return results;
    }

    /// <summary>All elements of the page. The copy that follows the pointer during a drag comes last and is none of them.</summary>
    private static IEnumerable<Element> PageElements(Document document) => document.Elements.TakeWhile(static e => e.TagName != StylePlace.CopyHolder);

    /// <summary>The first match, or null.</summary>
    private static Element? First(IEnumerable<Element> elements, string selector)
    {
        var list = ParseStrict(selector);
        var siblings = new SiblingIndex();
        foreach (var el in elements)
            if (list.Matches(el, null, siblings)) return el;
        return null;
    }

    /// <summary>Appends every match.</summary>
    private static void Collect(IEnumerable<Element> elements, string selector, List<Element> results)
    {
        var list = ParseStrict(selector);
        var siblings = new SiblingIndex();
        foreach (var el in elements)
            if (list.Matches(el, null, siblings)) results.Add(el);
    }

    /// <summary>A selector in code is fixed text, so a mistake in it is an error of the caller.</summary>
    private static SelectorList ParseStrict(string selector)
    {
        var diagnostics = new DiagnosticBag();
        var list = SelectorParser.Parse(selector ?? "", "", 1, diagnostics);
        if (diagnostics.Items.Count > 0) throw new ArgumentException($"\"{selector}\": {diagnostics.Items[0].Message}. {diagnostics.Items[0].Hint}", nameof(selector));
        return list;
    }
}
