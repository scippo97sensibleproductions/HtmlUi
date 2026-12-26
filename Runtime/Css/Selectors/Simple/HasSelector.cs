#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A :has pseudo-class; each argument is matched with the element as :scope.</summary>
internal sealed class HasSelector(ComplexSelector[] chains) : SimpleSelector
{
    /// <summary>Specificity of :has is that of its strongest argument.</summary>
    internal override int Specificity => Max(chains);

    /// <summary>Marks the compound as containing :has, which may not be nested.</summary>
    internal override bool HasHas => true;

    /// <summary>True when any argument chain matches with this element as :scope.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
    {
        foreach (var chain in chains)
            if (AnyCandidateMatches(chain, element, siblings)) return true;
        return false;
    }

    /// <summary>The first combinator decides where matches can be: below the scope, or in its following siblings' trees.</summary>
    private static bool AnyCandidateMatches(ComplexSelector chain, Element scope, SiblingIndex? siblings)
    {
        bool below = chain.Links[1] is Combinator.Child or Combinator.Descendant;
        var boundary = below ? scope : scope.ParentElement;
        var candidate = below ? scope.FirstElementChild : scope.NextElementSibling;
        // With one compound after > or +, only children or the next sibling can match.
        if (chain.Links.Length == 2 && chain.Links[1] == Combinator.Adjacent) return candidate != null && SelectorMatcher.Matches(chain, candidate, scope, siblings);
        bool onlyLevel = chain.Links.Length == 2 && chain.Links[1] is (Combinator.Child or Combinator.Sibling);
        for (; candidate != null; candidate = onlyLevel ? candidate.NextElementSibling : NextInside(boundary, candidate))
            if (SelectorMatcher.Matches(chain, candidate, scope, siblings)) return true;
        return false;
    }

    /// <summary>Next element in depth-first order, never stepping past <paramref name="boundary"/>.</summary>
    private static Element? NextInside(Element? boundary, Element element)
    {
        if (element.FirstElementChild is { } child) return child;
        for (var e = element; e != null && e != boundary; e = e.ParentElement)
            if (e.NextElementSibling is { } next) return next;
        return null;
    }

    /// <summary>Strongest specificity among the argument chains.</summary>
    private static int Max(ComplexSelector[] chains)
    {
        int best = 0;
        for (int i = 0; i < chains.Length; i++)
            if (chains[i].Specificity > best) best = chains[i].Specificity;
        return best;
    }
}
