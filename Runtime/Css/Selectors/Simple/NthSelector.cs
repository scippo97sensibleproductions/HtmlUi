#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>An nth pseudo-class: a formula over the position among siblings.</summary>
internal sealed class NthSelector(NthFormula formula, bool fromEnd, bool ofType) : SimpleSelector
{
    /// <summary>Tests the element's (counted or cached) sibling position against the formula.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => formula.Matches(siblings?.Position(StylePlace.Of(element), ofType, fromEnd) ?? SiblingIndex.Count(StylePlace.Of(element), ofType, fromEnd));
}
