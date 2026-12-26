#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>One compiled test inside a compound; matching, specificity and flags come from the concrete kind.</summary>
internal abstract class SimpleSelector
{
    /// <summary>True when this test holds on the element. <paramref name="scope"/> is the :scope for :has arguments.</summary>
    internal abstract bool Matches(Element element, Element? scope, SiblingIndex? siblings = null);

    /// <summary>Packed specificity contribution; most selectors count as one class.</summary>
    internal virtual int Specificity => Css.Specificity.Class;

    /// <summary>True when this test contains :has (which may not be nested).</summary>
    internal virtual bool HasHas => false;
}
