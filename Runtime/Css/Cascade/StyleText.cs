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
        if (!name.StartsWith("--", StringComparison.Ordinal)) name = ToLowerAscii(name);
        string text = StyleDeclarations.Apply(element.GetAttribute("style") ?? "", name, value?.Trim() ?? "");
        element.SetAttribute("style", text.Length > 0 ? text : null);
    }

    // Property names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }
}
