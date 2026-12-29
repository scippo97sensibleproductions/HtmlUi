#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Matches a complex selector right to left without allocating.</summary>
internal static class SelectorMatcher
{
    /// <summary>Tests a whole complex selector against one element.</summary>
    internal static bool Matches(ComplexSelector selector, Element element, Element? scope, SiblingIndex? siblings = null)
        => MatchFrom(selector, selector.Compounds.Length - 1, element, scope, siblings) == MatchOutcome.Matched;

    /// <summary>Matches compound <paramref name="index"/> against the element, then the rest to its left.</summary>
    private static MatchOutcome MatchFrom(ComplexSelector selector, int index, Element element, Element? scope, SiblingIndex? siblings)
    {
        if (!selector.Compounds[index].Matches(element, scope, siblings)) return MatchOutcome.FailsHere;
        if (index == 0) return MatchOutcome.Matched;
        return selector.Links[index] switch
        {
            Combinator.Child => StylePlace.Of(element).ParentElement is { } parent
                ? MatchFrom(selector, index - 1, parent, scope, siblings) : MatchOutcome.FailsForAllAncestors,
            Combinator.Adjacent => StylePlace.Of(element).PreviousElementSibling is { } previous
                ? MatchFrom(selector, index - 1, previous, scope, siblings) : MatchOutcome.FailsForAllSiblings,
            Combinator.Sibling => MatchSiblings(selector, index - 1, element, scope, siblings),
            _ => MatchAncestors(selector, index - 1, element, scope, siblings),
        };
    }

    /// <summary>Tries the rest of the chain against each earlier sibling until one fits.</summary>
    private static MatchOutcome MatchSiblings(ComplexSelector selector, int index, Element from, Element? scope, SiblingIndex? siblings)
    {
        for (var e = StylePlace.Of(from).PreviousElementSibling; e != null; e = e.PreviousElementSibling)
        {
            var outcome = MatchFrom(selector, index, e, scope, siblings);
            if (outcome != MatchOutcome.FailsHere) return outcome;
        }
        return MatchOutcome.FailsForAllSiblings;
    }

    /// <summary>Tries the rest of the chain against each ancestor until one fits.</summary>
    private static MatchOutcome MatchAncestors(ComplexSelector selector, int index, Element from, Element? scope, SiblingIndex? siblings)
    {
        for (var e = StylePlace.Of(from).ParentElement; e != null; e = e.ParentElement)
        {
            var outcome = MatchFrom(selector, index, e, scope, siblings);
            if (outcome is MatchOutcome.Matched or MatchOutcome.FailsForAllAncestors) return outcome;
        }
        return MatchOutcome.FailsForAllAncestors;
    }
}
