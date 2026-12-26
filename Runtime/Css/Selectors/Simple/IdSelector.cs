#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>An id selector; ids compare ordinally.</summary>
internal sealed class IdSelector(string name) : SimpleSelector
{
    /// <summary>Id as written (case-sensitive).</summary>
    internal string Name => name;

    /// <summary>An id selector counts in the highest specificity column.</summary>
    internal override int Specificity => Css.Specificity.Id;

    /// <summary>Exact ordinal id match.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => string.Equals(element.Id, name, StringComparison.Ordinal);
}
