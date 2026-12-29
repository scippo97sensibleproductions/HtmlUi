#nullable enable
using System;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>Decides when a press becomes a drag, and gives all input to the drag for as long as there is one.</summary>
internal sealed class DragInput(DragController drag, KeyDrag keys, PointerController pointer, FocusController focus, Func<PaintOrder?> paintOrder, Func<float, float, Element?> hitTest)
{
    /// <summary>A press that moves less than this is a click.</summary>
    private const float ThresholdPx = 4f;

    private Element? pressed;
    private (float X, float Y) pressedAt;
    private (float X, float Y) grab;
    private (float X, float Y) at;
    private bool isHandling;

    /// <summary>The element that is being dragged, or null.</summary>
    public Element? Source => drag.Source;

    /// <summary>True while an element follows the pointer.</summary>
    public bool IsByPointer => drag.Source != null && !keys.IsActive;

    /// <summary>What is under the pointer while it drags, or null.</summary>
    public Element? Under { get; private set; }

    /// <summary>A press on an element; it may become a drag.</summary>
    public void Press(Element hovered, float x, float y)
    {
        pressed = DragRules.DraggableAt(hovered);
        pressedAt = (x, y);
        if (pressed?.GetBox() is { } box && paintOrder() is { } order && BoxBounds.TryGetLocal(order, box, x, y, out float localX, out float localY)) grab = (localX, localY);
        else pressed = null;
    }

    /// <summary>True when the drag took the move.</summary>
    public bool PointerMove(float x, float y)
    {
        at = (x, y);
        if (!IsByPointer && !TryStart(x, y)) return false;
        if (!IsByPointer) return true; // A listener ended it at once.
        if (!float.IsFinite(x) || !float.IsFinite(y)) return PointerLeave();
        Under = hitTest(x, y);
        drag.Over(Under, x, y);
        return true;
    }

    /// <summary>True when the drag took the press. A press ends a drag of the keyboard or gamepad and then does what it always does.</summary>
    public bool PointerDown()
    {
        if (keys.IsActive) keys.Cancel();
        return IsByPointer;
    }

    /// <summary>The primary button drops. True when the drag took the release, which is then no click.</summary>
    public bool PointerUp(int button)
    {
        if (button == 0) pressed = null;
        if (!IsByPointer) return false;
        if (button != 0) return true;
        pointer.Resume(at.X, at.Y);
        drag.Drop();
        return true;
    }

    /// <summary>Without a pointer its drag cannot go on. True when there was one.</summary>
    public bool PointerLeave()
    {
        pressed = null;
        if (!IsByPointer) return false;
        drag.Cancel();
        return true;
    }

    /// <summary>
    /// The grab key picks up and puts down. False when there is nothing to pick up.
    /// A drag event handler that grabs, drops or cancels again while a step is running is dropped:
    /// the keyboard-drag and pointer-drag state machines would otherwise desync (active with no
    /// source, or a source with no drag), leaving a phantom drag that never ends.
    /// </summary>
    public bool Grab()
    {
        if (isHandling) return false;
        isHandling = true;
        try { return SubmitCore() || keys.Grab(); }
        finally { isHandling = false; }
    }

    /// <summary>The submit key puts a carried element down. False without a drag.</summary>
    public bool Submit()
    {
        if (isHandling) return false;
        isHandling = true;
        try { return SubmitCore(); }
        finally { isHandling = false; }
    }

    private bool SubmitCore()
    {
        if (keys.IsActive) keys.Place();
        else return IsByPointer;
        return true;
    }

    /// <summary>The back key gives up the drag and does nothing else. False without a drag.</summary>
    public bool Cancel()
    {
        if (isHandling) return false;
        isHandling = true;
        try { return CancelCore(); }
        finally { isHandling = false; }
    }

    private bool CancelCore()
    {
        if (keys.IsActive) keys.Cancel();
        else if (IsByPointer)
        {
            pointer.Resume(at.X, at.Y);
            drag.Cancel();
        }
        else return false;
        return true;
    }

    /// <summary>A direction during a drag; null without one, when it moves the focus as usual.</summary>
    public bool? Navigate(NavDirection direction) => keys.IsActive ? keys.Navigate(direction) : IsByPointer ? false : null;

    /// <summary>The Tab key during a drag; null without one.</summary>
    public bool? MoveOn(bool backwards) => keys.IsActive ? keys.MoveOn(backwards) : IsByPointer ? false : null;

    /// <summary>Ends the drag of an element that is gone, disabled or behind a dialog, and looks again at what is under it.</summary>
    public void Refresh()
    {
        if (pressed != null && !IsUsable(pressed)) pressed = null;
        if (drag.Source is { } source && !IsUsable(source)) Cancel();
        if (IsByPointer)
        {
            Under = hitTest(at.X, at.Y);
            if (DragRules.TargetAt(Under) != drag.Target) drag.Over(Under, at.X, at.Y);
        }
        else keys.Refresh();
    }

    private bool IsUsable(Element element) => element.IsAttachedToDocument && DragRules.IsEnabled(element) && ModalScope.Allows(focus.Modal, element);

    /// <summary>The start of the drag ends the press, so its release is no click. A prevented one leaves the press alone.</summary>
    private bool TryStart(float x, float y)
    {
        if (pressed is not { } source) return false;
        float movedX = x - pressedAt.X, movedY = y - pressedAt.Y;
        if (!(movedX * movedX + movedY * movedY >= ThresholdPx * ThresholdPx)) return false;
        pressed = null;
        if (!DragRules.CanDrag(source) || !drag.Start(source, grab.X, grab.Y, pressedAt.X, pressedAt.Y)) return false;
        pointer.Leave();
        return true;
    }
}
