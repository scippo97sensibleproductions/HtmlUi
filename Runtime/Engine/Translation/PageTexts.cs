#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Finds the texts of a page that a player reads: its text and the attributes that are shown. Templates count too.</summary>
public static class PageTexts
{
    /// <summary>Put this on an element whose text is the same in every language, such as a name.</summary>
    public const string KeepAttribute = "data-keep-text";

    /// <summary>Attributes whose text a player reads.</summary>
    private static readonly string[] ShownAttributes = ["placeholder", "title", "alt"];

    /// <summary>Replaces every text by its translation.</summary>
    public static void Translate(Document document, TranslationTable table)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(table);
        if (document.Body != null) Visit(document.Body, table.Translate);
    }

    /// <summary>Lists every text once, in the order of the page.</summary>
    public static IReadOnlyList<string> Collect(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var found = new List<string>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        if (document.Body != null)
        {
            Visit(document.Body, text =>
            {
                string key = TranslationTable.KeyOf(text);
                if (HasLetter(key) && known.Add(key)) found.Add(key);
                return text;
            });
        }
        return found;
    }

    /// <summary>Applies a text transform to body text and shown attributes, skipping style/script and kept subtrees.</summary>
    private static void Visit(Element element, Func<string, string> change)
    {
        if (element.TagName is "style" or "script" || element.HasAttribute(KeepAttribute)) return;
        foreach (string name in ShownAttributes) VisitAttribute(element, name, change);
        if (FormControls.IsInput(element) && FormControls.IsButton(element)) VisitAttribute(element, "value", change);
        foreach (Node child in element.ChildList)
        {
            if (child is TextNode text) text.Data = change(text.Data);
            else if (child is Element inner) Visit(inner, change);
        }
    }

    /// <summary>Transforms one shown attribute when present and changed.</summary>
    private static void VisitAttribute(Element element, string name, Func<string, string> change)
    {
        if (element.GetAttribute(name) is not { } text) return;
        string changed = change(text);
        if (changed != text) element.SetAttribute(name, changed);
    }

    /// <summary>True when the text contains any letter (numbers/punctuation are not collected).</summary>
    private static bool HasLetter(string text)
    {
        foreach (char c in text)
            if (char.IsLetter(c)) return true;
        return false;
    }
}
