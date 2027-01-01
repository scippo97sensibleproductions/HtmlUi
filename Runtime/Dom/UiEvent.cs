#nullable enable
namespace HtmlUi.Dom;

/// <summary>Input or lifecycle event travelling the tree; propagation stops are honoured by the dispatcher.</summary>
public sealed class UiEvent
{
    private bool stopPropagation;

    /// <summary>Creates an event. Pointer and drag events carry <see cref="X"/>/<see cref="Y"/> in CSS px; key events carry <see cref="Key"/>.</summary>
    public UiEvent(string type, bool bubbles = true)
    {
        Type = type;
        Bubbles = bubbles;
    }

    /// <summary>Event name, such as <c>click</c>, <c>input</c> or <c>change</c>.</summary>
    public string Type { get; }

    /// <summary>Whether the event travels from the target up to the root.</summary>
    public bool Bubbles { get; }

    /// <summary>The element the event was dispatched on; set by <see cref="Element.DispatchEvent"/>.</summary>
    public Element? Target { get; internal set; }

    /// <summary>The element whose listener is running right now; null between dispatches.</summary>
    public Element? CurrentTarget { get; internal set; }

    /// <summary>Pointer x in CSS px from the left of the page; 0 for non-pointer events.</summary>
    public float X { get; set; }

    /// <summary>Pointer y in CSS px from the top of the page; 0 for non-pointer events.</summary>
    public float Y { get; set; }

    /// <summary>Pointer button: 0 primary, 1 secondary, 2 middle; -1 when the event is about no button.</summary>
    public int Button { get; set; }

    /// <summary>Key name for keyboard events, or null.</summary>
    public string? Key { get; set; }

    /// <summary>CSS property name, for transitionend events; null in others.</summary>
    public string? PropertyName { get; set; }

    /// <summary>@keyframes name, for animationend events; null in others.</summary>
    public string? AnimationName { get; set; }

    /// <summary>The element that is being dragged, in all drag events; null in others.</summary>
    public Element? Dragged { get; set; }

    /// <summary>In dragend: true when a target took the drop, false when the drag was cancelled or refused.</summary>
    public bool Dropped { get; set; }

    /// <summary>True after a listener called <see cref="PreventDefault"/>.</summary>
    public bool DefaultPrevented { get; private set; }

    /// <summary>True when a listener stopped the event from reaching further ancestors.</summary>
    internal bool PropagationStopped => stopPropagation;

    /// <summary>Marks the default action (for example click) as handled.</summary>
    public void PreventDefault()
    {
        DefaultPrevented = true;
        PreventedBy ??= CurrentTarget;
    }

    /// <summary>The element whose listener called <see cref="PreventDefault"/> first; in dragover it is the one that accepts.</summary>
    internal Element? PreventedBy { get; private set; }

    /// <summary>Stops the event from reaching further ancestors.</summary>
    public void StopPropagation() { stopPropagation = true; }

    /// <summary>Clears a previous dispatch so the event object can be reused safely.</summary>
    internal void ResetForDispatch()
    {
        stopPropagation = false;
    }
}