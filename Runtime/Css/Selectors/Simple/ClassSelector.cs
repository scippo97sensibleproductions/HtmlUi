#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A class selector; reads the element's class list.</summary>
internal sealed class ClassSelector(string name) : SimpleSelector
{
    /// <summary>Class name as written (case-sensitive).</summary>
    internal string Name => name;

    /// <summary>True when the element's class list contains the name.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => element.ClassList != null && element.ClassList.Contains(name);
}
