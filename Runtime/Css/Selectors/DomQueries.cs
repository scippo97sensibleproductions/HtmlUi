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
        return QuerySelector(document.Root, selector, includeSelf: true);
    }

    /// <summary>All document descendants matching the selector, in tree order.</summary>
    public static IReadOnlyList<Element> QuerySelectorAll(this Document document, string selector)
    {
        var results = new List<Element>();
        if (document == null) return results;
        Collect(document.Root, true, selector, results);
        return results;
    }

    /// <summary>First element descendant matching the selector, or null.</summary>
    public static Element? QuerySelector(this Element element, string selector)
        => QuerySelector(element, selector, includeSelf: false);

    /// <summary>All element descendants matching the selector, in tree order.</summary>
    public static IReadOnlyList<Element> QuerySelectorAll(this Element element, string selector)
    {
        var results = new List<Element>();
        Collect(element, false, selector, results);
        return results;
    }

    /// <summary>First match in the subtree of <paramref name="start"/>, optionally including it.</summary>
    private static Element? QuerySelector(Element? start, string selector, bool includeSelf)
    {
        if (start == null) return null;
        var list = ParseStrict(selector);
        var siblings = new SiblingIndex();
        foreach (var el in (includeSelf ? start.Subtree() : start.Subtree().Skip(1)))
            if (list.Matches(el, null, siblings)) return el;
        return null;
    }

    /// <summary>Appends every match in the subtree of <paramref name="start"/>, optionally including it.</summary>
    private static void Collect(Element? start, bool includeSelf, string selector, List<Element> results)
    {
        if (start == null) return;
        var list = ParseStrict(selector);
        var siblings = new SiblingIndex();
        foreach (var el in (includeSelf ? start.Subtree() : start.Subtree().Skip(1)))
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
