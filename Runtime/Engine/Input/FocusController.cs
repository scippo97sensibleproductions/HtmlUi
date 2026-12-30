#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Owns which element holds focus, the blur and focus events that accompany every change, and the modal scope that keeps focus inside an open dialog.</summary>
internal sealed class FocusController
{
    private readonly Document document;
    private readonly List<(Element Dialog, Element? ReturnTo)> stack = [];
    private readonly List<Element> focusedChain = [];
    private Element? focused;
    private bool focusedVisible;
    private bool refreshedOnce;
    private Element? modal;
    private int focusDepth;
    private bool focusLoopReported;

    /// <summary>Creates the controller for one document; the document is the only input the controller ever reads.</summary>
    public FocusController(Document document) => this.document = document;

    /// <summary>The element currently holding focus, or null.</summary>
    public Element? Focused => focused;

    /// <summary>The open dialog as of the last Refresh, or null when none is open.</summary>
    public Element? Modal => modal;

    /// <summary>Raised after the element states and the blur/focus events, with the new element or null.</summary>
    public event Action<Element?>? Changed;

    /// <summary>Most nested focus moves allowed before a looping handler is cut off; see <see cref="Focus"/>.</summary>
    private const int MaxFocusDepth = 8;

    /// <summary>
    /// Moves focus to an element that can take it inside the current modal scope; returns false with no effect otherwise.
    /// Focus state is updated before any event fires, and a handler that moves focus itself ends the outdated move.
    /// Nested moves from inside a focus/blur handler or the Changed notification are bounded: past
    /// <see cref="MaxFocusDepth"/> the move is refused and HTML010 is reported once, so two listeners that keep
    /// handing focus back and forth settle instead of overflowing the stack.
    /// </summary>
    public bool Focus(Element element, bool visible)
    {
        if (element == null || !ReferenceEquals(element.OwnerDocument, document) || !FocusRules.CanFocus(element) || !ModalScope.Allows(modal, element)) return false;
        if (focusDepth >= MaxFocusDepth)
        {
            ReportFocusLoop(element);
            return false;
        }
        focusDepth++;
        try { return FocusCore(element, visible); }
        finally { focusDepth--; }
    }

    /// <summary>HTML010 once when focus/blur/Changed handlers keep moving the focus.</summary>
    private void ReportFocusLoop(Element element)
    {
        if (focusLoopReported) return;
        focusLoopReported = true;
        document.Diagnostics.Warn("HTML010", $"focus handlers keep moving the focus (last move to '{Describe(element)}'), so the move was refused and focus settled",
            "do not move the focus from inside a focus, blur or FocusChanged handler unconditionally; only move it when it is not already there",
            "", element.SourceLine, element.SourceColumn);
    }

    /// <summary>Names an element for diagnostics: its id, else its tag and source position.</summary>
    private static string Describe(Element element) => element.Id.Length > 0 ? element.Id : $"<{element.TagName}> at line {element.SourceLine}";

    private bool FocusCore(Element element, bool visible)
    {
        if (ReferenceEquals(element, focused))
        {
            bool wasVisible = (element.State & ElementState.FocusVisible) != 0;
            SetFocusedState(element, visible);
            focusedVisible = visible;
            return wasVisible != visible;
        }

        Element? old = focused;
        ApplyFocus(element, visible);
        if (old != null)
        {
            old.DispatchEvent(new UiEvent("blur", bubbles: false));
            if (!ReferenceEquals(focused, element)) return true;
            // The blur handler may have disabled or detached the target; it must not receive focus then.
            if (!FocusRules.CanFocus(element) || !element.IsAttachedToDocument || !ModalScope.Allows(modal, element))
            {
                ClearFocusState(element);
                focused = null;
                focusedVisible = false;
                Changed?.Invoke(null);
                return true;
            }
        }
        element.DispatchEvent(new UiEvent("focus", bubbles: false));
        if (!ReferenceEquals(focused, element)) return true;
        // A focus handler may have disabled or detached the element; clear focus in that case.
        if (!FocusRules.CanFocus(element) || !ModalScope.Allows(modal, element))
        {
            ClearFocusState(element);
            focused = null;
            focusedVisible = false;
            Changed?.Invoke(null);
            return true;
        }
        Changed?.Invoke(focused);
        return true;
    }

    /// <summary>
    /// Clears the current focus, firing blur on the old element and Changed with null; a no-op when nothing is focused.
    /// A blur handler that moves the focus keeps it (the Changed notification is then skipped), and a handler that
    /// blurs again from inside the notification is bounded by the same depth as <see cref="Focus"/>.
    /// </summary>
    public void Blur()
    {
        Element? old = focused;
        if (old == null) return;
        ClearFocusState(old);
        focused = null;
        focusedVisible = false;
        // Read the focus back through the property, so a blur handler that refocused is seen (kept) and the notification skipped.
        old.DispatchEvent(new UiEvent("blur", bubbles: false));
        if (Focused != null) return;
        if (focusDepth >= MaxFocusDepth) { ReportFocusLoop(old); return; }
        focusDepth++;
        try { Changed?.Invoke(null); }
        finally { focusDepth--; }
    }

    /// <summary>
    /// Reconciles focus with the document after a style update: opens push the previous focus for later restore, closes
    /// restore it, and a focused element that can no longer be focused (or left the document) loses focus.
    /// Returns true when the focus changed; allocates nothing when nothing changed.
    /// </summary>
    public bool Refresh()
    {
        UpdateFocusedChain();
        bool visible = focused != null ? focusedVisible : true;
        bool changed = ReconcileModal(visible);
        if (!changed)
        {
            if (focused != null && (!ReferenceEquals(focused.OwnerDocument, document) || !focused.IsAttachedToDocument || !FocusRules.CanFocus(focused) || !ModalScope.Allows(modal, focused)))
            {
                Blur();
                changed = true;
            }
            else if (!refreshedOnce && modal == null && focused == null)
            {
                Element? auto = FindAutofocus(document.Root);
                if (auto != null && Focus(auto, true)) changed = true;
            }
        }
        refreshedOnce = true;
        return changed;
    }

    /// <summary>Brings focus in line with the open dialog: pushes/pops the restore stack, moves or restores focus.</summary>
    private bool ReconcileModal(bool visible)
    {
        Element? current = ModalScope.Find(document);
        if (ReferenceEquals(current, modal)) return false;
        modal = current;

        Element? restore = null;
        bool popped = false;
        while (stack.Count > 0 && !ModalScope.IsOpen(stack[^1].Dialog))
        {
            restore = stack[^1].ReturnTo;
            popped = true;
            stack.RemoveAt(stack.Count - 1);
        }

        if (current != null && (stack.Count == 0 || !ReferenceEquals(stack[^1].Dialog, current)))
        {
            stack.Add((current, focused));
            Element? target = FindModalTarget(current);
            return target != null ? Focus(target, visible) : BlurToNull();
        }

        if (popped)
        {
            if (restore != null && restore.IsAttachedToDocument && FocusRules.CanFocus(restore) && ModalScope.Allows(current, restore))
                return Focus(restore, visible);
            return BlurToNull();
        }

        return false;
    }

    /// <summary>Blurs when something is focused; reports whether anything changed.</summary>
    private bool BlurToNull()
    {
        if (focused == null) return false;
        Blur();
        return true;
    }

    /// <summary>Switches state from the old element to the new one.</summary>
    private void ApplyFocus(Element element, bool visible)
    {
        Element? old = focused;
        if (old != null) ClearFocusState(old);
        focused = element;
        focusedVisible = visible;
        SetFocusedState(element, visible);
    }

    /// <summary>Sets Focus (and FocusVisible when asked) plus the focus-within chain.</summary>
    private void SetFocusedState(Element element, bool visible)
    {
        ElementState state = (element.State | ElementState.Focus) & ~ElementState.FocusVisible;
        element.State = visible ? state | ElementState.FocusVisible : state;
        if (focusedChain.Count == 0) MarkFocusedChain(element);
    }

    /// <summary>Marks the element and every ancestor FocusWithin, remembering the chain.</summary>
    private void MarkFocusedChain(Element element)
    {
        for (var at = element; at != null; at = at.ParentElement)
        {
            at.State |= ElementState.FocusWithin;
            focusedChain.Add(at);
        }
    }

    /// <summary>The focused element may have been moved to other ancestors.</summary>
    private void UpdateFocusedChain()
    {
        if (focused == null) return;
        int i = 0;
        for (var at = focused; at != null; at = at.ParentElement, i++)
            if (i >= focusedChain.Count || focusedChain[i] != at) break;
            else if (at.ParentElement == null && i == focusedChain.Count - 1) return;
        foreach (var ancestor in focusedChain) ancestor.State &= ~ElementState.FocusWithin;
        focusedChain.Clear();
        MarkFocusedChain(focused);
    }

    /// <summary>The chain is remembered because the element may have been removed from its ancestors.</summary>
    private void ClearFocusState(Element element)
    {
        element.State &= ~(ElementState.Focus | ElementState.FocusVisible);
        foreach (var ancestor in focusedChain) ancestor.State &= ~ElementState.FocusWithin;
        focusedChain.Clear();
    }

    /// <summary>Autofocus inside the dialog wins, else its first navigable control.</summary>
    private static Element? FindModalTarget(Element dialog)
    {
        Element? firstFocusable = null;
        foreach (Element element in dialog.Subtree())
        {
            if (!FocusRules.CanFocus(element)) continue;
            if (element.HasAttribute("autofocus")) return element;
            if (firstFocusable == null && FocusRules.CanNavigateTo(element)) firstFocusable = element;
        }
        return firstFocusable;
    }

    /// <summary>First autofocus element that can take focus, in tree order.</summary>
    private static Element? FindAutofocus(Element? root)
    {
        if (root == null) return null;
        foreach (Element element in root.Subtree())
            if (element.HasAttribute("autofocus") && FocusRules.CanFocus(element)) return element;
        return null;
    }
}
