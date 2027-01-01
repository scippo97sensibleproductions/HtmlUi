#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>
/// Turns the moves and presses of one pointer into hover, active and clicks. States change before events are sent, so
/// a handler that calls the controller again finds it in order; the events of the interrupted change are then dropped.
/// </summary>
internal sealed class PointerController(Func<float, float, Element?> hitTest, Action<Element> activate)
{
    private const int ButtonCount = 3;

    /// <summary>The button of an event that is about none.</summary>
    private const int NoButton = -1;

    private readonly List<Element> hoverChain = [];
    private readonly List<Element> activeChain = [];
    private float x;
    private float y;
    private bool isInside;
    private Element? pressed;
    private int hoverChanges;
    private double lastDownTime = -1;
    private float lastDownX;
    private float lastDownY;
    private Element? lastDownTarget;

    /// <summary>True when the latest press was a double click on the same target as the one before it.</summary>
    public bool WasDoubleClick { get; private set; }

    /// <summary>The innermost element under the pointer, or null.</summary>
    public Element? Hovered => hoverChain.Count > 0 ? hoverChain[0] : null;

    /// <summary>Moves the pointer to a point of the page.</summary>
    public void Move(float pageX, float pageY)
    {
        if (!float.IsFinite(pageX) || !float.IsFinite(pageY))
        {
            Leave();
            return;
        }
        bool moved = !isInside || x != pageX || y != pageY;
        (x, y, isInside) = (pageX, pageY, true);
        Refresh();
        if (moved && Hovered is { } target && target.Closest(static e => e.HasListener("pointermove")) != null) Send(target, "pointermove", NoButton);
    }

    /// <summary>Puts the pointer back on the page after a drag; the next refresh looks at what is under it.</summary>
    public void Resume(float pageX, float pageY) => (x, y, isInside) = (pageX, pageY, true);

    /// <summary>Looks again at what is under the pointer, for content that moved.</summary>
    public void Refresh()
    {
        if (isInside) Hover(hitTest(x, y) is { IsAttachedToDocument: true } hit ? hit : null);
    }

    /// <summary>Forgets hover and press; a later release is no click.</summary>
    public void Leave()
    {
        isInside = false;
        ReleasePress();
        Hover(null);
    }

    /// <summary>False when a listener prevented the press, which then neither clicks nor focuses nor drags.</summary>
    public bool Down(int button, double timeSeconds = 0)
    {
        if (button is < 0 or >= ButtonCount) return false;
        WasDoubleClick = button == 0 && Hovered != null && Hovered == lastDownTarget
            && timeSeconds > lastDownTime && timeSeconds - lastDownTime <= 0.5
            && (x - lastDownX) * (x - lastDownX) + (y - lastDownY) * (y - lastDownY) <= 16f;
        if (button == 0) { (lastDownTime, lastDownX, lastDownY, lastDownTarget) = (timeSeconds, x, y, Hovered); Press(Hovered); }
        if (Hovered is not { } target || Send(target, "pointerdown", button))
        {
            if (button == 1 && Hovered is { } menuTarget) Send(menuTarget, "contextmenu", button);
            if (WasDoubleClick && Hovered is { } clickTarget) Send(clickTarget, "dblclick", button);
            return true;
        }
        if (button == 0) pressed = null;
        return false;
    }

    /// <summary>Releases a button and activates the pressed control when released over it.</summary>
    public void Up(int button)
    {
        if (button is < 0 or >= ButtonCount) return;
        var released = pressed;
        if (button == 0) ReleasePress();
        if (Hovered is not { } target) return;
        Send(target, "pointerup", button);
        if (button == 0 && released != null && IsClick(released, target)) activate(target);
    }

    private bool Send(Element target, string type, int button) => target.DispatchEvent(new UiEvent(type) { X = x, Y = y, Button = button });

    /// <summary>A press on the text inside a button may end anywhere on that button.</summary>
    private static bool IsClick(Element pressed, Element released)
    {
        var target = pressed.Closest(FocusRules.IsFocusTarget) ?? pressed;
        return pressed.IsAttachedToDocument && !target.HasAttribute("disabled") && released.Closest(e => e == target) != null;
    }

    /// <summary>Starts a press on an element (replacing any before).</summary>
    private void Press(Element? element)
    {
        ReleasePress();
        pressed = element;
        ShowPress();
    }

    /// <summary>Clears the press and its active styling.</summary>
    private void ReleasePress()
    {
        pressed = null;
        ShowPress();
    }

    /// <summary>What was pressed looks pressed only while the pointer is over it.</summary>
    private void ShowPress()
    {
        foreach (var element in activeChain) element.State &= ~ElementState.Active;
        activeChain.Clear();
        for (var e = pressed; e != null; e = e.ParentElement)
        {
            if (!hoverChain.Contains(e)) continue;
            activeChain.Add(e);
            e.State |= ElementState.Active;
        }
    }

    /// <summary>Moves hover: updates the chain, state bits, and enter/leave events.</summary>
    private void Hover(Element? element)
    {
        if (element == Hovered) return;
        var left = hoverChain.ToArray();
        hoverChain.Clear();
        for (var e = element; e != null; e = e.ParentElement) hoverChain.Add(e);
        var entered = hoverChain.ToArray();

        int shared = 0;
        while (shared < left.Length && shared < entered.Length && left[^(shared + 1)] == entered[^(shared + 1)]) shared++;
        var leaving = left.AsSpan(0, left.Length - shared);
        var entering = entered.AsSpan(0, entered.Length - shared);
        foreach (var e in leaving) e.State &= ~ElementState.Hover;
        foreach (var e in entering) e.State |= ElementState.Hover;

        ShowPress();

        int change = ++hoverChanges;
        for (int i = 0; i < leaving.Length && change == hoverChanges; i++) leaving[i].DispatchEvent(new UiEvent("pointerleave", bubbles: false) { X = x, Y = y, Button = NoButton });
        for (int i = entering.Length - 1; i >= 0 && change == hoverChanges; i--) entering[i].DispatchEvent(new UiEvent("pointerenter", bubbles: false) { X = x, Y = y, Button = NoButton });
    }
}
