#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Changes single properties of the style attribute of an element from code.</summary>
public static class StyleText
{
    /// <summary>Sets one property, such as "width" to "40%". Null or an empty text removes it.</summary>
    public static void SetStyle(this Element element, string property, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(property)) return;
        string name = property.Trim();
        if (!name.StartsWith("--", StringComparison.Ordinal)) name = HtmlTags.ToLowerAscii(name);
        string text = StyleDeclarations.Apply(element.GetAttribute("style") ?? "", name, value?.Trim() ?? "");
        element.SetAttribute("style", text.Length > 0 ? text : null);
    }

    // Property names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
}
