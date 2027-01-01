#nullable enable
using System.Globalization;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Which elements can hold the keyboard or gamepad focus.</summary>
internal static class FocusRules
{
    /// <summary>True for controls, links with an href and elements with a tabindex, unless disabled, detached or not shown.</summary>
    public static bool CanFocus(Element? element)
        => element != null && element.IsAttachedToDocument && IsFocusTarget(element) && !element.HasAttribute("disabled") && IsShown(element);

    /// <summary>True for what Tab, arrow keys and gamepad reach. A negative tabindex leaves an element to the pointer and to code. SelectInput moves between options.</summary>
    public static bool CanNavigateTo(Element? element) => CanFocus(element) && !(TabIndexOf(element!) < 0) && !FormControls.IsOption(element!);

    /// <summary>True for elements that react to a click, whether or not they can right now.</summary>
    public static bool IsFocusTarget(Element element)
        => FormControls.IsControl(element) || SelectControl.SelectOf(element) != null || element.TagName == "a" && element.HasAttribute("href") || element.TagName == "summary" || TabIndexOf(element) != null;

    /// <summary>The number in the tabindex attribute, or null without a valid one.</summary>
    public static int? TabIndexOf(Element element)
        => int.TryParse(element.GetAttribute("tabindex"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) ? index : null;

    /// <summary>Rendered and not visibility:hidden.</summary>
    private static bool IsShown(Element element)
        => ElementStyles.Find(element) is { IsRendered: true, Main.Visibility: Visibility.Visible };
}
