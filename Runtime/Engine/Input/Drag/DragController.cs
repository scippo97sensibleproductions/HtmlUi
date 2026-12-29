#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>
/// One drag from dragstart to dragend, whichever device moves it: its events, states and picture. A listener may end the
/// drag or change the page in any event; what is left of the interrupted step is then dropped.
/// </summary>
internal sealed class DragController
{
    private readonly List<Element> overChain = [];
    private DragImage? image;
    private Element? acceptor;
    private float x;
    private float y;
    private int run;

    /// <summary>The element that is being dragged, or null.</summary>
    public Element? Source { get; private set; }

    /// <summary>The element that gets the drag events now, or null.</summary>
    public Element? Target { get; private set; }

    /// <summary>Starts a drag at a point of the page. False when a listener prevented it.</summary>
    public bool Start(Element source, float grabX, float grabY, float pageX, float pageY)
    {
        int started = ++run;
        (Source, x, y) = (source, pageX, pageY);
        bool isAllowed = Send(source, "dragstart", source);
        if (run != started) return false;
        if (!isAllowed)
        {
            Source = null;
            return false;
        }
        if (!DragRules.CanDrag(source))
        {
            Cancel();
            return false;
        }
        image = DragImage.Create(source, grabX, grabY);
        image?.MoveTo(x, y);
        source.State |= ElementState.Dragging;
        return true;
    }

    /// <summary>Moves the drag over an element, or over nothing, and asks there whether a drop is welcome.</summary>
    public void Over(Element? element, float pageX, float pageY)
    {
        if (Source is not { } source) return;
        MoveTo(pageX, pageY);
        int current = run;
        var target = DragRules.TargetAt(element);
        if (target != Target)
        {
            var left = Target;
            Target = target;
            acceptor = null;
            if (target != null) Send(target, "dragenter", source);
            if (run != current) return;
            if (left is { IsAttachedToDocument: true }) Send(left, "dragleave", source);
            if (run != current) return;
        }
        acceptor = null;
        if (target != null)
        {
            var over = EventAt("dragover", source);
            target.DispatchEvent(over);
            if (run != current) return;
            acceptor = over.PreventedBy;
        }
        ShowOver();
    }

    /// <summary>Moves only the picture.</summary>
    public void MoveTo(float pageX, float pageY)
    {
        (x, y) = (pageX, pageY);
        image?.MoveTo(x, y);
    }

    /// <summary>Drops on the present target; false when it did not accept, which ends the drag like a cancel.</summary>
    public bool Drop() => End(isDrop: acceptor != null && Target is { IsAttachedToDocument: true });

    /// <summary>Ends the drag without a drop.</summary>
    public void Cancel() => End(isDrop: false);

    /// <summary>All traces are gone before the last events are sent, so a listener may move the element or start again.</summary>
    private bool End(bool isDrop)
    {
        if (Source is not { } source) return false;
        var target = Target;
        run++;
        image?.Remove();
        image = null;
        Source = Target = acceptor = null;
        ShowOver();
        source.State &= ~ElementState.Dragging;

        if (target is { IsAttachedToDocument: true }) Send(target, isDrop ? "drop" : "dragleave", source);
        var end = EventAt("dragend", source);
        end.Dropped = isDrop;
        source.DispatchEvent(end);
        return isDrop;
    }

    /// <summary>Marks what would take the drop: the element that accepted and those between it and the pointer.</summary>
    private void ShowOver()
    {
        var before = overChain.ToArray();
        overChain.Clear();
        if (acceptor != null)
            for (var e = Target; e != null; e = e == acceptor ? null : e.ParentElement) overChain.Add(e);
        foreach (var e in before)
            if (!overChain.Contains(e)) e.State &= ~ElementState.DragOver;
        foreach (var e in overChain) e.State |= ElementState.DragOver;
    }

    private bool Send(Element target, string type, Element source) => target.DispatchEvent(EventAt(type, source));

    private UiEvent EventAt(string type, Element source) => new(type) { X = x, Y = y, Dragged = source };
}
