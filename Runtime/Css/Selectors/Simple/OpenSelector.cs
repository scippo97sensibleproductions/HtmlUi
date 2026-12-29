#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>:open matches a dialog that is shown and a select whose list is shown.</summary>
internal sealed class OpenSelector : SimpleSelector
{
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
        => (element.State & ElementState.Open) != 0 || element.TagName == "dialog" && element.HasAttribute("open");
}
