#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>What a click, the submit key and the back key do, whichever device they come from.</summary>
internal sealed class ClickActions(Document document, FocusController focus, SelectInput selects, Action<Element> focusLabelled)
{
    /// <summary>Raised when a control was clicked or submitted and no listener prevented it.</summary>
    public event EventHandler<ActivatedEventArgs>? Activated;

    /// <summary>True while a click is being processed; a handler that submits again must not recurse through here.</summary>
    private bool isClicking;

    /// <summary>Re-entry guard for <see cref="Click"/>; see <see cref="Click"/>.</summary>
    private bool TryEnterClick()
    {
        if (isClicking) return false;
        isClicking = true;
        return true;
    }

    /// <summary>Leaves <see cref="Click"/>; runs even when a listener threw.</summary>
    private void ExitClick() => isClicking = false;

    /// <summary>Clicks the focused control, or the button of its form while a text field is edited. False without a focus.</summary>
    public bool Submit(bool isEditing)
    {
        if (focus.Focused is not { } focused) return false;
        Click(isEditing && ElementCommands.SubmitButtonOf(focused) is { } button ? button : focused);
        return true;
    }

    /// <summary>
    /// The back key: a cancel event on the open dialog, else on the body. Unless prevented, it clicks the control that
    /// data-cancel names, or closes the dialog.
    /// </summary>
    public bool Cancel()
    {
        var modal = focus.Modal;
        if ((modal ?? document.Body) is not { } scope) return false;
        if (!scope.DispatchEvent(new UiEvent("cancel"))) return true;
        if (ElementCommands.CancelButtonOf(scope) is { } button) Click(button);
        else if (modal != null) ElementCommands.Close(modal);
        else return false;
        return true;
    }

    /// <summary>A disabled control gets no click event, whichever key or button asks for it.</summary>
    /// <remarks>
    /// Re-entering while a click is being processed (a click or <see cref="Activated"/> handler that submits,
    /// clicks or cancels again) is dropped: without this the handlers climb the call stack through
    /// <see cref="Submit(bool)"/> indefinitely, even though each nested dispatch is individually bounded.
    /// </remarks>
    public void Click(Element target)
    {
        if (!TryEnterClick()) return;
        try { ClickCore(target); }
        finally { ExitClick(); }
    }

    private void ClickCore(Element target)
    {
        if (target.Closest(FocusRules.IsFocusTarget)?.HasAttribute("disabled") == true) return;
        if (!target.DispatchEvent(new UiEvent("click"))) return;
        if (target.Closest(FocusRules.IsFocusTarget) is not { } control)
        {
            if (target.Closest(static e => e.TagName == "label") is not { } label || FormInput.ControlOf(label) is not { } labelled) return;
            if (labelled.HasAttribute("disabled")) return;
            if (!ModalScope.Allows(focus.Modal, labelled)) return;
            if (!FocusRules.CanFocus(labelled)) return;
            focusLabelled(labelled);
            if (labelled.HasAttribute("disabled") || !FocusRules.CanFocus(labelled)) return;
            // The labelled control receives its own click (synthetic, per HTML label activation).
            if (!labelled.DispatchEvent(new UiEvent("click"))) return;
            FormInput.Click(labelled);
            ElementCommands.Run(labelled);
            Activated?.Invoke(this, new ActivatedEventArgs(labelled));
            return;
        }
        if (control.HasAttribute("disabled")) return; // A listener may have disabled it.
        if (!selects.Click(control)) FormInput.Click(control);
        ElementCommands.ToggleDetails(control);
        ElementCommands.Run(control);
        Activated?.Invoke(this, new ActivatedEventArgs(control));
    }
}
