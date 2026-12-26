#nullable enable
using System;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>
/// Hands pointer, keyboard and gamepad input to the parts that deal with focus, clicks, forms and scrolling. All positions are in CSS px.
/// While a dialog is open, only its own elements take part.
/// </summary>
internal sealed class PageInput
{
    private readonly Document document;
    private readonly Func<PaintOrder?> paintOrder;
    private readonly FocusController focus;
    private readonly PointerController pointer;
    private readonly ScrollController scroll;
    private readonly ScrollbarDrag scrollbar;

    /// <summary>Form-control behaviour (text fields, sliders, checkables).</summary>
    private readonly FormInput forms = new();

    /// <summary>Spatial arrow navigation.</summary>
    private readonly FocusNavigator navigator;
    private readonly ClickActions clicks;
    private Element? hoveredControl;
    private float pointerX;
    private float pointerY;

    /// <summary>Wires focus, pointer, scrolling, forms and clicks; focus changes also start/end text editing.</summary>
    public PageInput(Document document, Func<PaintOrder?> paintOrder)
    {
        this.document = document;
        this.paintOrder = paintOrder;
        focus = new FocusController(document);
        scroll = new ScrollController(document);
        navigator = new FocusNavigator(document, focus, paintOrder);
        clicks = new ClickActions(document, focus, element => Focus(element, visible: false));
        pointer = new PointerController((x, y) => HitTest(x, y)?.Element, clicks.Click);
        scrollbar = new ScrollbarDrag(scroll);
        focus.Changed += element =>
        {
            forms.FocusChanged(element);
            FocusChanged?.Invoke(element);
        };
    }

    /// <summary>Element with keyboard/gamepad focus, or null.</summary>
    public Element? Focused => focus.Focused;

    /// <summary>Open modal dialog root, or null.</summary>
    public Element? Modal => focus.Modal;

    /// <summary>Raised when the focus moves, with null when nothing has it any more.</summary>
    public event Action<Element?>? FocusChanged;

    /// <summary>Raised when the pointer comes over another control that can be used, with null when it is over none.</summary>
    public event Action<Element?>? HoverChanged;

    /// <summary>Raised when a control was clicked or submitted and no listener prevented it.</summary>
    public event Action<Element>? Activated
    {
        add => clicks.Activated += value;
        remove => clicks.Activated -= value;
    }

    /// <summary>The text field that is being edited, or null.</summary>
    public TextField? Field => forms.Field;

    /// <summary>What is under the pointer, or null.</summary>
    public Element? Hovered => pointer.Hovered;

    /// <summary>True while a slider, a scrollbar or a selection follows the pointer, wherever it goes.</summary>
    public bool IsDragging => scrollbar.Box != null || forms.Dragged != null;

    /// <summary>Brings focus, drags and hover in line with a page that changed.</summary>
    public void Refresh()
    {
        focus.Refresh();
        forms.Refresh(focus.Modal);
        pointer.Refresh();
    }

    /// <summary>Brings only hover in line, for content that moved under a resting pointer.</summary>
    public void RefreshHover() => pointer.Refresh();

    /// <summary>While something is dragged, nothing else reacts to the pointer.</summary>
    public void PointerMove(float x, float y)
    {
        (pointerX, pointerY) = (x, y);
        if (scrollbar.Box is { } scrolled)
        {
            if (TryGetLocal(scrolled, out float barX, out float barY)) scrollbar.Move(barX, barY);
            return;
        }
        if (forms.Dragged is { } control)
        {
            if (TryGetLocal(control.GetBox(), out float localX, out _)) forms.Drag(localX);
            return;
        }
        var before = pointer.Hovered;
        pointer.Move(x, y);
        ReportHover();
        if (pointer.Hovered is { } hovered && hovered != before && IsFocusOnHover(focus.Modal ?? document.Body))
            FocusNearest(hovered, visible: true);
    }

    /// <summary>A press focuses the control under it, unless a listener prevents that; one next to all controls keeps the focus, for the gamepad.</summary>
    public void PointerDown(int button)
    {
        if (button == 0 && TryDragScrollbar(pointer.Hovered?.GetBox())) return;
        if (!pointer.Down(button) || button != 0 || pointer.Hovered is not { } hovered) return;
        FocusNearest(hovered, visible: false);
        if (hovered.Closest(FocusRules.IsFocusTarget) is { } control && TryGetLocal(control.GetBox(), out float x, out _)) forms.Press(control, x);
    }

    /// <summary>Releases a button; the primary release ends any drag first.</summary>
    public void PointerUp(int button)
    {
        if (button == 0) EndDrag();
        pointer.Up(button);
    }

    /// <summary>Pointer left: drags end and hover clears.</summary>
    public void PointerLeave()
    {
        EndDrag();
        pointer.Leave();
        ReportHover();
    }

    /// <summary>Scrolls whatever is under the pointer.</summary>
    public void Wheel(float dx, float dy) => scroll.Wheel(pointer.Hovered?.GetBox(), dx, dy);

    /// <summary>The topmost box at a point that may receive input.</summary>
    public LayoutBox? HitTest(float x, float y)
        => paintOrder() is { } order && HitTester.HitTest(order, x, y) is { } box && ModalScope.Allows(focus.Modal, box.Element) ? box : null;

    /// <summary>Moves focus and scrolls the target into view.</summary>
    public bool Focus(Element? element, bool visible)
    {
        if (element == null || !focus.Focus(element, visible)) return false;
        scroll.ScrollIntoView(element.GetBox());
        return true;
    }

    /// <summary>Takes the focus away entirely.</summary>
    public void Blur() => focus.Blur();

    /// <summary>Moves the focus in a direction. At the edge nothing happens.</summary>
    public bool Navigate(NavDirection direction)
        => focus.Focused is { } slider && FormInput.Navigate(slider, direction) || Focus(navigator.Next(direction), visible: true);

    /// <summary>What the Tab key does: focuses the next or the previous control in the order of the page.</summary>
    public bool MoveFocus(bool backwards) => Focus(TabOrder.Next(document, focus.Modal, focus.Focused, backwards), visible: true);

    /// <summary>Clicks the focused control; a text field in a form clicks the button of the form.</summary>
    public bool Submit()
    {
        forms.Field?.Commit();
        return clicks.Submit(isEditing: forms.Field != null);
    }

    /// <summary>The back key; false when the page has no use for it.</summary>
    public bool Cancel() => clicks.Cancel();

    /// <summary>Walks up from the hovered box looking for a scrollbar to grab.</summary>
    private bool TryDragScrollbar(LayoutBox? under)
    {
        for (var box = under; box != null; box = box.Parent)
            if (TryGetLocal(box, out float x, out float y) && scrollbar.Begin(box, x, y)) return true;
        return false;
    }

    /// <summary>Ends scrollbar and form drags together.</summary>
    private void EndDrag()
    {
        scrollbar.End();
        forms.Release();
    }

    /// <summary>Pointer position in a box's local space via the paint order.</summary>
    private bool TryGetLocal(LayoutBox? box, out float x, out float y)
    {
        (x, y) = (0f, 0f);
        return box != null && paintOrder() is { } order && BoxBounds.TryGetLocal(order, box, pointerX, pointerY, out x, out y);
    }

    /// <summary>The body speaks for the whole page; a dialog can also ask for it alone.</summary>
    private bool IsFocusOnHover(Element? scope)
        => scope?.HasAttribute("data-focus-on-hover") == true || document.Body?.HasAttribute("data-focus-on-hover") == true;

    /// <summary>Raises HoverChanged when the hovered control changes.</summary>
    private void ReportHover()
    {
        var control = pointer.Hovered?.Closest(FocusRules.CanFocus);
        if (control == hoveredControl) return;
        hoveredControl = control;
        HoverChanged?.Invoke(control);
    }

    /// <summary>Focuses the nearest focusable ancestor-or-self of an element.</summary>
    private void FocusNearest(Element element, bool visible)
    {
        if (element.Closest(FocusRules.CanFocus) is { } control && control != focus.Focused) Focus(control, visible);
    }
}
