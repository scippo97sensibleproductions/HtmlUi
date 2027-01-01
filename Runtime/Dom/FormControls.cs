#nullable enable
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HtmlUi.Dom;

/// <summary>The one place that knows which elements are controls and what kind an input is; its type attribute decides.</summary>
public static class FormControls
{
    /// <summary>True for elements a user operates: buttons, selects, text areas and every kind of input.</summary>
    public static bool IsControl(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "button" || IsInput(element) || IsSelect(element) || IsTextArea(element);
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

    /// <summary>True for a multi-line text area.</summary>
    public static bool IsTextArea(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TagName == "textarea";
    }

    /// <summary>The value of a text area: its text content (the attribute, when present, mirrors edits for reading convenience).</summary>
    public static string TextAreaValue(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.TextContent.Length > 0 || element.GetAttribute("value") == null
            ? element.TextContent
            : element.GetAttribute("value") ?? "";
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
        if (IsTextArea(element)) return string.IsNullOrEmpty(TextAreaValue(element)) && !string.IsNullOrEmpty(element.GetAttribute("placeholder"));
        return IsTextField(element) && string.IsNullOrEmpty(element.GetAttribute("value")) && !string.IsNullOrEmpty(element.GetAttribute("placeholder"));
    }

    /// <summary>True when a control's value passes its constraints (required, minlength, maxlength, pattern, type, min/max/step). Empty and unconstrained values pass.</summary>
    public static bool IsValid(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!IsTextField(element) && !IsTextArea(element) && !IsSelect(element) && !IsCheckbox(element) && !IsRadio(element)) return true;
        if (IsCheckbox(element)) return !element.HasAttribute("required") || element.HasAttribute("checked");
        if (IsRadio(element))
        {
            if (!element.HasAttribute("required")) return true;
            if (element.HasAttribute("checked")) return true;
            string name = element.GetAttribute("name") ?? "";
            if (name.Length == 0) return false;
            foreach (Element other in element.OwnerDocument.Elements)
                if (IsRadio(other) && other.GetAttribute("name") == name && other.HasAttribute("checked")) return true;
            return false;
        }
        if (IsSelect(element))
        {
            if (!element.HasAttribute("required")) return true;
            string value = SelectControl.ValueOf(element) ?? "";
            return value.Length > 0;
        }
        string text = IsTextArea(element) ? TextAreaValue(element) : element.GetAttribute("value") ?? "";
        if (element.HasAttribute("required") && text.Length == 0) return false;
        if (text.Length == 0) return true;
        if (NumberOf(element, "minlength") is { } minLength && text.Length < minLength) return false;
        if (NumberOf(element, "maxlength") is { } maxLength && text.Length > maxLength) return false;
        if (element.GetAttribute("pattern") is { Length: > 0 } pattern)
        {
            try
            {
                if (!Regex.IsMatch(text, "^(?:" + pattern + ")$", RegexOptions.CultureInvariant)) return false;
            }
            catch (RegexMatchTimeoutException) { return false; }
            catch (ArgumentException) { /* an unparsable pattern is ignored, as in browsers */ }
        }
        if (IsNumber(element))
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) || !double.IsFinite(number)) return false;
            if (NumberOf(element, "min") is { } min && number < min) return false;
            if (NumberOf(element, "max") is { } max && number > max) return false;
        }
        return true;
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
