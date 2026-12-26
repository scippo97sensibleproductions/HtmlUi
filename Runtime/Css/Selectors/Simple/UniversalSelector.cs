#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>The universal selector; matches every element and adds no specificity.</summary>
internal sealed class UniversalSelector : SimpleSelector
{
    /// <summary>* adds no specificity.</summary>
    internal override int Specificity => 0;

    /// <summary>Matches every element.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null) => true;
}
