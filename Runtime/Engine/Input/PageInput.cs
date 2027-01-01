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
    private readonly DragInput drag;

    /// <summary>Form-control behaviour (text fields, sliders, checkables).</summary>
    private readonly FormInput forms = new();

    /// <summary>The open list of a select, if there is one.</summary>
    private readonly SelectInput selects;

    /// <summary>Spatial arrow navigation.</summary>
    private readonly FocusNavigator navigator;
    private readonly ClickActions clicks;
    private Element? hoveredControl;
    private float pointerX;
    private float pointerY;
    private double nowSeconds;

    /// <summary>The page time of the current frame, for telling a double click from two single ones.</summary>
    public void SetTime(double timeSeconds) => nowSeconds = timeSeconds;

    /// <summary>Wires focus, pointer, scrolling, forms and clicks; focus changes also start/end text editing.</summary>
    public PageInput(Document document, Func<PaintOrder?> paintOrder)
    {
        this.document = document;
        this.paintOrder = paintOrder;
        focus = new FocusController(document);
        scroll = new ScrollController(document);
        navigator = new FocusNavigator(document, focus, paintOrder);
        selects = new SelectInput(focus, (option, visible) => Focus(option, visible));
        clicks = new ClickActions(document, focus, selects, element => Focus(element, visible: false));
        pointer = new PointerController((x, y) => HitTest(x, y)?.Element, clicks.Click);
        scrollbar = new ScrollbarDrag(scroll);
        var dragged = new DragController();
        var keys = new KeyDrag(document, dragged, focus, navigator, paintOrder, element => Focus(element, visible: true));
        drag = new DragInput(dragged, keys, pointer, focus, paintOrder, (x, y) => HitTest(x, y)?.Element);
        focus.Changed += element =>
        {
            forms.FocusChanged(element);
            selects.FocusChanged(element);
            FocusChanged?.Invoke(this, new FocusChangedEventArgs(element));
        };
    }

    /// <summary>Element with keyboard/gamepad focus, or null.</summary>
    public Element? Focused => focus.Focused;

    /// <summary>Open modal dialog root, or null.</summary>
    public Element? Modal => focus.Modal;

    /// <summary>Raised when the focus moves, with null when nothing has it any more.</summary>
    public event EventHandler<FocusChangedEventArgs>? FocusChanged;

    /// <summary>Raised when the pointer comes over another control that can be used, with null when it is over none.</summary>
    public event EventHandler<HoverChangedEventArgs>? HoverChanged;

    /// <summary>Raised when a control was clicked or submitted and no listener prevented it.</summary>
    public event EventHandler<ActivatedEventArgs>? Activated
    {
        add => clicks.Activated += value;
        remove => clicks.Activated -= value;
    }

    /// <summary>The text field that is being edited, or null.</summary>
    public TextField? Field => forms.Field;

    /// <summary>What is under the pointer, or null.</summary>
    public Element? Hovered => drag.IsByPointer ? drag.Under : pointer.Hovered;

    /// <summary>The draggable that is on its way, by pointer or by keys, or null.</summary>
    public Element? DraggedElement => drag.Source;

    /// <summary>True while a slider, a scrollbar, a selection or a draggable follows the pointer, wherever it goes.</summary>
    public bool IsDragging => scrollbar.Box != null || forms.Dragged != null || drag.IsByPointer;

    /// <summary>Brings focus, drags and hover in line with a page that changed.</summary>
    public void Refresh()
    {
        selects.Refresh();
        focus.Refresh();
        forms.Refresh(focus.Modal);
        drag.Refresh();
        pointer.Refresh();
    }

    /// <summary>Brings only hover in line, for content that moved under a resting pointer.</summary>
    public void RefreshHover()
    {
        drag.Refresh();
        pointer.Refresh();
    }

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
            if (TryGetLocal(control.GetBox(), out float localX, out float localY)) forms.Drag(localX, localY);
            return;
        }
        if (drag.PointerMove(x, y))
        {
            ReportHover();
            return;
        }
        var before = pointer.Hovered;
        pointer.Move(x, y);
        ReportHover();
        if (pointer.Hovered is not { } hovered || hovered == before || drag.Source != null) return;
        if (selects.IsOpen) selects.Hover(hovered);
        else if (IsFocusOnHover(focus.Modal ?? document.Body))
            FocusNearest(hovered, visible: true);
    }

    /// <summary>A press focuses the control under it, unless a listener prevents that; one next to all controls keeps the focus, for the gamepad.</summary>
    public void PointerDown(int button)
    {
        if (drag.PointerDown()) return;
        selects.Press(pointer.Hovered, UnderPointer);
        if (button == 0 && TryDragScrollbar(UnderPointer)) return;
        if (!pointer.Down(button, nowSeconds) || button != 0 || pointer.Hovered is not { } hovered) return;
        FocusNearest(hovered, visible: false);
        if (hovered.Closest(FocusRules.IsFocusTarget) is { } control && TryGetLocal(control.GetBox(), out float x, out float y))
        {
            if (pointer.WasDoubleClick) forms.PressWord(control, x, y); else forms.Press(control, x, y);
        }
        if (forms.Dragged == null && !selects.IsOpen) drag.Press(hovered, pointerX, pointerY);
    }

    /// <summary>Releases a button; the primary release ends any drag first.</summary>
    public void PointerUp(int button)
    {
        if (button == 0) EndDrag();
        if (drag.PointerUp(button)) return;
        pointer.Up(button);
    }

    /// <summary>Pointer left: drags end and hover clears.</summary>
    public void PointerLeave()
    {
        EndDrag();
        drag.PointerLeave();
        pointer.Leave();
        ReportHover();
    }

    /// <summary>Scrolls whatever is under the pointer.</summary>
    public void Wheel(float dx, float dy) => scroll.Wheel(UnderPointer, dx, dy);

    /// <summary>The box under the pointer, also during a drag. The empty parts of an open list belong to the select, whose own box is elsewhere.</summary>
    private LayoutBox? UnderPointer
        => Hovered is not { } hovered ? null : selects.IsOpenListOf(hovered) ? HitTest(pointerX, pointerY) : hovered.GetBox();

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
    {
        if (drag.Navigate(direction) is { } moved) return moved;
        if (selects.IsOpen) return selects.Navigate(direction);
        return focus.Focused is { } slider && FormInput.Navigate(slider, direction) || Focus(navigator.Next(direction), visible: true);
    }

    /// <summary>What the Tab key does: focuses the next or the previous control in the order of the page.</summary>
    public bool MoveFocus(bool backwards)
    {
        if (drag.MoveOn(backwards) is { } moved) return moved;
        selects.Close();
        return Focus(TabOrder.Next(document, focus.Modal, focus.Focused, backwards), visible: true);
    }

    /// <summary>Clicks the focused control; a text field in a form clicks the button of the form.</summary>
    public bool Submit()
    {
        if (drag.Submit()) return true;
        forms.Field?.Commit();
        return clicks.Submit(isEditing: forms.Field != null);
    }

    /// <summary>The back key; false when the page has no use for it. It ends only a drag or closes only an open list when there is one.</summary>
    public bool Cancel() => drag.Cancel() || selects.Close() || clicks.Cancel();

    /// <summary>The grab key: picks up the focused draggable, or puts down the one that is carried. Not from inside an open list.</summary>
    public bool Grab() => forms.Field == null && !selects.IsOpen && drag.Grab();

    /// <summary>Ends a drag without a drop; false without one.</summary>
    public bool CancelDrag() => drag.Cancel();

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
        HoverChanged?.Invoke(this, new HoverChangedEventArgs(control));
    }

    /// <summary>Focuses the nearest focusable ancestor-or-self of an element.</summary>
    private void FocusNearest(Element element, bool visible)
    {
        if (element.Closest(FocusRules.CanFocus) is { } control && control != focus.Focused) Focus(control, visible);
    }
}
