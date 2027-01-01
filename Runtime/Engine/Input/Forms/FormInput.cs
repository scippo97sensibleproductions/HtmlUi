#nullable enable
using HtmlUi.Dom;
using HtmlUi.Layout;
using System.Linq;

namespace HtmlUi.Engine;

/// <summary>What input does to form controls: text fields, sliders, checkboxes and radio buttons.</summary>
internal sealed class FormInput
{
    private TextField? editing;
    private Element? dragged;
    private bool hasMoved;

    /// <summary>The text field being edited, or null.</summary>
    public TextField? Field => editing;

    /// <summary>A text field is edited for as long as it has the focus.</summary>
    public void FocusChanged(Element? focused)
    {
        if (editing?.Element == focused) return;
        var left = editing;
        editing = focused != null && (FormControls.IsTextField(focused) || FormControls.IsTextArea(focused)) && !focused.HasAttribute("readonly") ? new TextField(focused) : null;
        left?.End();
    }

    /// <summary>Starts to drag a slider or to select text; the place is relative to the control.</summary>
    public void Press(Element control, float localX, float localY = 0f)
    {
        if (control.HasAttribute("disabled")) return;
        if (editing?.Element == control) editing.PointTo(localX, localY, select: false);
        else if (!FormControls.IsRange(control)) return;
        dragged = control;
        hasMoved = false;
        Drag(localX, localY);
    }

    /// <summary>A double click in a text field selects the word under it; a drag from there extends the selection.</summary>
    public void PressWord(Element control, float localX, float localY = 0f)
    {
        if (control.HasAttribute("disabled") || editing?.Element != control) return;
        editing.PointToWord(localX, localY);
        dragged = control;
        hasMoved = false;
    }

    /// <summary>Control currently being dragged/selected, or null.</summary>
    public Element? Dragged => dragged;

    /// <summary>Drags by local x: caret for text fields, value for sliders.</summary>
    public void Drag(float localX, float localY = 0f)
    {
        if (dragged == null) return;
        if (editing?.Element == dragged) editing.PointTo(localX, localY, select: true);
        else if (dragged.GetBox() is { Width: > 0f } box) hasMoved |= SetRange(dragged, RangeValue.Of(dragged).WithFraction(RangeFraction(box, localX)));
    }

    /// <summary>Ends a drag without a change event when the control was removed or a dialog covers it now.</summary>
    public void Refresh(Element? modal)
    {
        if (dragged != null && (!dragged.IsAttachedToDocument || !ModalScope.Allows(modal, dragged))) dragged = null;
    }

    /// <summary>Finishes a drag; change fires only when the value actually moved and the control is still there to hear it.</summary>
    public void Release()
    {
        if (dragged == null) return;
        var control = dragged;
        dragged = null;
        if (hasMoved && control.IsAttachedToDocument) control.DispatchEvent(new UiEvent("change"));
    }

    /// <summary>Left and right move a slider that has the focus; false when the focus should move instead.</summary>
    public static bool Navigate(Element focused, NavDirection direction)
    {
        if (!FormControls.IsRange(focused) || direction is NavDirection.Up or NavDirection.Down) return false;
        if (SetRange(focused, RangeValue.Of(focused).StepBy(direction == NavDirection.Right ? 1 : -1))) focused.DispatchEvent(new UiEvent("change"));
        return true;
    }

    /// <summary>What a click does to a checkbox or radio button.</summary>
    public static void Click(Element control)
    {
        if (FormControls.IsCheckbox(control)) control.ToggleAttribute("checked", !control.HasAttribute("checked"));
        else if (FormControls.IsRadio(control) && !control.HasAttribute("checked")) Choose(control);
        else return;
        control.DispatchEvent(new UiEvent("input"));
        control.DispatchEvent(new UiEvent("change"));
    }

    /// <summary>The control a label belongs to: the one its for attribute names, else the first one inside it.</summary>
    public static Element? ControlOf(Element label)
    {
        if (label.GetAttribute("for") is { } id) return label.OwnerDocument.GetElementById(id) is { } named && FormControls.IsControl(named) ? named : null;
        return label.Subtree().FirstOrDefault(FormControls.IsControl);
    }

    /// <summary>Radio buttons with the same name exclude each other, scoped to the same form (or no form).</summary>
    internal static void Choose(Element radio)
    {
        string? name = radio.GetAttribute("name");
        if (string.IsNullOrEmpty(name)) { radio.SetAttribute("checked", ""); return; }
        var form = radio.Closest(static e => e.TagName == "form");
        foreach (var other in radio.OwnerDocument.Elements)
        {
            if (ReferenceEquals(other, radio)) continue;
            if (!FormControls.IsRadio(other) || other.GetAttribute("name") != name) continue;
            if (!ReferenceEquals(other.Closest(static e => e.TagName == "form"), form)) continue;
            other.RemoveAttribute("checked");
        }
        radio.SetAttribute("checked", "");
    }

    /// <summary>The middle of the thumb follows the pointer; the thumb is as wide as the slider's ::after box.</summary>
    private static float RangeFraction(LayoutBox box, float localX)
    {
        float thumb = box.Children.FirstOrDefault(static c => c.Kind == BoxKind.After)?.Width ?? 0f;
        float left = box.Border.Left, travel = box.Width - left - box.Border.Right - thumb;
        return travel > 0f ? (localX - left - thumb / 2f) / travel : 0f;
    }

    /// <summary>Writes a new slider value and fires input; false when unchanged.</summary>
    private static bool SetRange(Element control, RangeValue value)
    {
        if (value.Value == RangeValue.Of(control).Value) return false;
        control.SetAttribute("value", value.Text);
        control.DispatchEvent(new UiEvent("input"));
        return true;
    }
}
