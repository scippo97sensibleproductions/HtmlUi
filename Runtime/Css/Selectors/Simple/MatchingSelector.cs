#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>An :is, :where or :not functional pseudo-class over a nested list.</summary>
internal sealed class MatchingSelector(MatchingKind kind, SelectorList list) : SimpleSelector
{
    /// <summary>:where adds nothing; :is/:not take the strongest argument's specificity.</summary>
    internal override int Specificity => kind == MatchingKind.Where ? 0 : Max(list);

    /// <summary>True when the argument list itself contains :has.</summary>
    internal override bool HasHas => list.HasHas;

    /// <summary>:is/:where match the list; :not matches its negation.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
    {
        bool hit = list.Matches(element, scope, siblings);
        return kind == MatchingKind.Not ? !hit : hit;
    }

    /// <summary>Strongest specificity among the list items.</summary>
    private static int Max(SelectorList list)
    {
        int best = 0;
        for (int i = 0; i < list.Items.Count; i++)
            if (list.Items[i].Specificity > best) best = list.Items[i].Specificity;
        return best;
    }
}
