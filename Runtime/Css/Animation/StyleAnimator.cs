#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Moves all running animations of a document forward.</summary>
internal sealed class StyleAnimator
{
    private readonly List<(Element Element, PseudoElement Pseudo, AnimatedStyle Style)> running = [];

    /// <summary>True while any element has a running animation or transition.</summary>
    public bool IsRunning => running.Count > 0;

    /// <summary>Forgets all elements; a restyle of the document reports the ones that still exist.</summary>
    public void Clear() => running.Clear();

    /// <summary>Starts ticking an element's animated style when something on it is running.</summary>
    public void Track(Element element, PseudoElement pseudo, AnimatedStyle style)
    {
        if (style.IsRunning) running.Add((element, pseudo, style));
    }

    /// <summary>Returns what has to be redone; Style when children inherit a value that moved.</summary>
    public DirtyKind Tick(double time)
    {
        var changes = DirtyKind.None;
        for (int i = running.Count - 1; i >= 0; i--)
        {
            var (element, pseudo, style) = running[i];
            var moved = style.Tick(time, out bool changedInherited);
            style.DispatchEndEvents(element);
            if (StyleEngine.ChangesContent(moved)) element.MarkContentChanged();
            changes |= moved;
            if (changedInherited && pseudo is PseudoElement.None or PseudoElement.Picker && element.FirstElementChild != null) changes |= DirtyKind.Style;
            if (!style.IsRunning) running.RemoveAt(i);
        }
        return changes;
    }
}
