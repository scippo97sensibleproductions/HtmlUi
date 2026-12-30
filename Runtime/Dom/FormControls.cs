#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Dom;

/// <summary>The one place that knows which elements are controls and what kind an input is; its type attribute decides.</summary>
public static class FormControls
{
    /// <summary>True for elements a user operates: buttons, selects and every kind of input.</summary>
    public static bool IsControl(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "button" || IsInput(element) || IsSelect(element);
    }

    /// <summary>True for a dropdown list; SelectControl knows which of its options is chosen.</summary>
    public static bool IsSelect(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "select";
    }

    /// <summary>True for one entry of a dropdown list.</summary>
    public static bool IsOption(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "option";
    }

    /// <summary>True for input elements, whose content comes from attributes instead of children.</summary>
    public static bool IsInput(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "input";
    }

    /// <summary>True for inputs that take typed text. HTML treats a missing or unknown type as text.</summary>
    public static bool IsTextField(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) is not ("range" or "checkbox" or "radio" or "hidden" or "button" or "submit" or "reset");
    }

    /// <summary>True for a password field: text is masked and never copied to the clipboard.</summary>
    public static bool IsPassword(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) == "password";
    }

    /// <summary>True for a numeric text field; its typed value is kept inside its min/max.</summary>
    public static bool IsNumber(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) == "number";
    }

    /// <summary>True for a slider.</summary>
    public static bool IsRange(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) == "range";
    }

    /// <summary>True for a checkbox.</summary>
    public static bool IsCheckbox(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) == "checkbox";
    }

    /// <summary>True for a radio button.</summary>
    public static bool IsRadio(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsInput(element) && TypeOf(element) == "radio";
    }

    /// <summary>True for button elements and for inputs that act like a button and show their value as a label.</summary>
    public static bool IsButton(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "button" || IsInput(element) && TypeOf(element) is "button" or "submit" or "reset";
    }

    /// <summary>True for the buttons that Enter in a text field may click; a button without a type is one.</summary>
    public static bool IsSubmitButton(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsButton(element) && TypeOf(element) is not ("button" or "reset");
    }

    /// <summary>True while an empty text field shows its placeholder.</summary>
    public static bool ShowsPlaceholder(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return IsTextField(element) && string.IsNullOrEmpty(element.GetAttribute("value")) && !string.IsNullOrEmpty(element.GetAttribute("placeholder"));
    }

    /// <summary>The number in an attribute such as min, or null when it is missing or malformed.</summary>
    public static double? NumberOf(Element element, string attribute)
    {
        ArgumentNullException.ThrowIfNull(element);
        return double.TryParse(element.GetAttribute(attribute), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number) ? number : null;
    }

    /// <summary>The input's type, trimmed and lower-cased, or null when absent; unknown types behave as text everywhere.</summary>
    private static string? TypeOf(Element element) => element.GetAttribute("type") is { } type ? HtmlTags.ToLowerAscii(type.Trim()) : null;
}
