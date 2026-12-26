#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Paint;

/// <summary>Remembers the caret and the selection of the text field that is being edited.</summary>
public static class ElementSelection
{
    /// <summary>Where selections live on elements; one of only two Paint-owned element slots.</summary>
    private static readonly ElementData<Holder> Selections = new();

    /// <summary>Caret and selection, or null while nobody edits the element.</summary>
    public static TextSelection? GetSelection(this Element element) => Selections[element]?.Selection;

    /// <summary>Shows a caret and a selection, or none. The page is only painted again when that is something new.</summary>
    public static void SetSelection(this Element element, TextSelection? selection)
    {
        if (element.GetSelection() == selection) return;
        (Selections[element] ??= new Holder()).Selection = selection;
        element.OwnerDocument.Invalidate(DirtyFlags.Paint);
    }

    /// <summary>Mutable holder so the slot can be updated in place.</summary>
    private sealed class Holder
    {
        /// <summary>Current caret/selection, or null.</summary>
        public TextSelection? Selection { get; set; }
    }
}
