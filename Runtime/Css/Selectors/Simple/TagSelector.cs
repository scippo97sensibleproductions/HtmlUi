#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A type selector; the name is stored lower-case and compared ordinally.</summary>
internal sealed class TagSelector(string name) : SimpleSelector
{
    /// <summary>Tag name, lower-cased.</summary>
    internal string Name => name;

    /// <summary>A type selector counts in the lowest specificity column.</summary>
    internal override int Specificity => Css.Specificity.Tag;

    /// <summary>Exact (lower-cased) tag match.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => string.Equals(element.TagName, name, StringComparison.Ordinal);
}
