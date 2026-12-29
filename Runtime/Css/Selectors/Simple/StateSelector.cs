#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A state pseudo-class; enabled and disabled apply to form controls only.</summary>
internal sealed class StateSelector(ElementState flag, bool wanted, bool formControlsOnly) : SimpleSelector
{
    /// <summary>Tests the state bit's presence against what this pseudo-class wants.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
    {
        if (formControlsOnly && !FormControls.IsControl(element) && !FormControls.IsOption(element)) return false;
        bool present = (element.State & flag) != 0;
        return present == wanted;
    }
}
