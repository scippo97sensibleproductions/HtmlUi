#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A compiled selector list; matching is the cascade's per-element test.</summary>
public sealed class SelectorList
{
    /// <summary>The compiled chains, one per comma item.</summary>
    internal ComplexSelector[] Complex { get; init; } = [];

    /// <summary>Every selector in the list, in source order.</summary>
    public IReadOnlyList<PseudoSelector> Items { get; internal init; } = [];

    /// <summary>True when :has appears anywhere; it cannot be nested.</summary>
    internal bool HasHas => Array.Exists(Complex, static c => c.HasHas);

    /// <summary>Reports whether any selector matches the element.</summary>
    public bool Matches(Element element) => Matches(element, null);

    /// <summary>With a scope and sibling cache: any chain matching is enough.</summary>
    internal bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
    {
        if (element == null || Complex == null) return false;
        for (int i = 0; i < Complex.Length; i++)
            if (SelectorMatcher.Matches(Complex[i], element, scope, siblings)) return true;
        return false;
    }

    /// <summary>Creates an empty list that matches nothing, used for failed parses.</summary>
    internal static SelectorList Empty()
        => new() { Complex = [], Items = [] };
}
