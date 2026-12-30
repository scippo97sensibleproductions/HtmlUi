#nullable enable
using System;
using HtmlUi.Engine;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Drives a UiPage from an input source: hover, press, scroll, navigation repeat and focus keys.</summary>
internal sealed class HtmlUiInput : IDisposable
{
    internal const float WheelNotchToPixels = 100f;
    internal const float MaxScrollNotches = 1e6f;

    /// <summary>Where input comes from.</summary>
    private readonly IHtmlUiInputSource source;

    /// <summary>Page being driven.</summary>
    private readonly UiPage page;

    /// <summary>Held-direction repeat for arrow navigation.</summary>
    private readonly NavigationRepeat navigation = new();

    /// <summary>Text-field editing driver.</summary>
    private readonly TextEditing editing;

    private bool hoverInside;
    private (float X, float Y, int Width, int Height) lastPointer;
    private bool skipNextFrame = true;

    /// <summary>Binds the driver to one page.</summary>
    public HtmlUiInput(IHtmlUiInputSource source, UiPage page, HtmlUiServices services)
    {
        this.source = source;
        this.page = page;
        editing = new TextEditing(page, services.Keyboard, services.Clipboard);
    }

    /// <summary>Forces the next Poll to skip input, so the press that opened the page is not consumed twice.</summary>
    public void SkipNextFrame() => skipNextFrame = true;

    /// <summary>Clears hover, held press, drag and navigation repeat, and stops listening to the keyboard until the next Poll.</summary>
    public void ClearHover()
    {
        hoverInside = false;
        navigation.Reset();
        page.PointerLeave();
        page.CancelDrag();
        editing.Dispose();
    }

    /// <summary>Reads the source once and forwards everything to the page.</summary>
    public void Poll(int width, int height, float deltaTime, double nowSeconds)
    {
        if (skipNextFrame)
        {
            skipNextFrame = false;
            return;
        }
        // A custom input source that throws (any exception type) must not abort the frame: each forwarded section is
        // contained so one broken getter cannot wedge hover, navigation or editing for later frames (control-flow exceptions excluded).
        try { PollPointer(width, height); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        try { PollScroll(); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        bool editingNow = false;
        try { editingNow = editing.Poll(nowSeconds); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        if (editingNow) navigation.Reset();
        else
        {
            try { PollNavigate(deltaTime); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
            try { if (source.SubmitPressed) page.Submit(); else if (source.GrabPressed) page.Grab(); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        }
        try { if (source.NextPressed) page.MoveFocus(); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        try { if (source.PreviousPressed) page.MoveFocus(backwards: true); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        try { if (source.CancelPressed) page.Cancel(); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
    }

    /// <summary>Stops listening to the keyboard.</summary>
    public void Dispose() => editing.Dispose();

    /// <summary>Hover/press forwarding in device px, flipped to top-down; drags keep reporting outside.</summary>
    private void PollPointer(int width, int height)
    {
        if (!source.PointerPresent)
        {
            if (hoverInside) { hoverInside = false; page.PointerLeave(); }
            return;
        }
        Vector2 p = source.PointerPosition;
        if (!float.IsFinite(p.x) || !float.IsFinite(p.y))
        {
            if (hoverInside) { hoverInside = false; page.PointerLeave(); }
            return;
        }
        float x = Mathf.Clamp(p.x, -1e6f, 1e6f);
        float yTopDown = Mathf.Clamp(height - p.y, -1e6f, 1e6f);
        bool inside = x >= 0f && x < width && yTopDown >= 0f && yTopDown < height;
        if (!inside && !(hoverInside && page.IsDragging))
        {
            if (hoverInside)
            {
                hoverInside = false;
                for (int button = 0; button < 3; button++)
                    if (source.PointerReleased(button)) page.PointerUp(button);
                page.PointerLeave();
            }
            return;
        }
        // A resting pointer costs nothing: the page itself looks again at what is under it when it changes.
        var pointer = (x, yTopDown, width, height);
        if (!hoverInside || pointer != lastPointer) page.PointerMove(x, yTopDown);
        hoverInside = true;
        lastPointer = pointer;
        for (int button = 0; button < 3; button++)
        {
            if (source.PointerPressed(button)) page.PointerDown(button);
            if (source.PointerReleased(button)) page.PointerUp(button);
        }
    }

    /// <summary>Wheel in device px (notches × 100 × scale), y inverted as devices report it.</summary>
    private void PollScroll()
    {
        Vector2 s = source.Scroll;
        if (!float.IsFinite(s.x) || !float.IsFinite(s.y)) return;
        float dx = Mathf.Clamp(s.x, -MaxScrollNotches, MaxScrollNotches);
        float dy = Mathf.Clamp(s.y, -MaxScrollNotches, MaxScrollNotches);
        if (dx == 0f && dy == 0f) return;
        float scale = page.Scale;
        if (!float.IsFinite(scale) || scale <= 0f) scale = 1f;
        page.Wheel(dx * WheelNotchToPixels * scale, -dy * WheelNotchToPixels * scale);
    }

    /// <summary>Arrow/stick navigation with repeat; non-finite axes reset the hold.</summary>
    private void PollNavigate(float deltaTime)
    {
        Vector2 nav = source.Navigate;
        if (!float.IsFinite(nav.x) || !float.IsFinite(nav.y))
        {
            navigation.Reset();
            return;
        }
        if (navigation.Poll(nav.x, nav.y, (double)deltaTime, out NavDirection direction)) page.Navigate(direction);
    }
}
