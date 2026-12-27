#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>The open dialog that keeps input to itself.</summary>
internal static class ModalScope
{
    /// <summary>The last open dialog in the document, or null.</summary>
    public static Element? Find(Document document)
    {
        Element? open = null;
        foreach (var element in document.Elements)
            if (element.TagName == "dialog" && IsOpen(element)) open = element;
        return open;
    }

    /// <summary>A dialog inside a closed one, or under display:none, cannot be seen, so it does not count as open.</summary>
    public static bool IsOpen(Element dialog)
        => dialog.IsAttachedToDocument
            && dialog.Closest(static e => e.TagName == "dialog" && !e.HasAttribute("open")) == null
            && HtmlUi.Css.ElementStyles.Find(dialog) is not { IsRendered: false };

    /// <summary>True when the element may receive input: everything may while no dialog is open.</summary>
    public static bool Allows(Element? modal, Element? element)
    {
        if (modal == null) return true;
        for (var current = element; current != null; current = current.ParentElement)
            if (ReferenceEquals(current, modal)) return true;
        return false;
    }
}
