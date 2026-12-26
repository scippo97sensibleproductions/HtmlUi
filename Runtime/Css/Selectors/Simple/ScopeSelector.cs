#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>The :scope anchor written by :has parsing; matches only the scoped element.</summary>
internal sealed class ScopeSelector : SimpleSelector
{
    /// <summary>The anchor adds no specificity of its own.</summary>
    internal override int Specificity => 0;

    /// <summary>Only the scoped element itself matches.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => scope != null && ReferenceEquals(element, scope);
}
