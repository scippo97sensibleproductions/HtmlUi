#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Paint;

/// <summary>Remembers the caret and the selection of the text field that is being edited.</summary>
public static class ElementSelection
{
    /// <summary>Where selections live on elements; one of only two Paint-owned element slots.</summary>
    private static readonly ElementData<Holder> Selections = new();

    /// <summary>Caret and selection, or null while nobody edits the element.</summary>
    public static TextSelection? GetSelection(this Element element) => Selections.Get(element)?.Selection;

    /// <summary>Shows a caret and a selection, or none. The page is only painted again when that is something new.</summary>
    public static void SetSelection(this Element element, TextSelection? selection)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (element.GetSelection() == selection) return;
        var holder = Selections.Get(element);
        if (holder == null) Selections.Set(element, holder = new Holder());
        holder.Selection = selection;
        element.OwnerDocument.Invalidate(DirtyKind.Paint);
    }

    /// <summary>Mutable holder so the slot can be updated in place.</summary>
    private sealed class Holder
    {
        /// <summary>Current caret/selection, or null.</summary>
        public TextSelection? Selection { get; set; }
    }
}
