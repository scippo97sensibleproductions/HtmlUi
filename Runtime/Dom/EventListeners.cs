#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Event handlers of one element by type. The arrays are never changed, so handlers may come and go while an event is sent.</summary>
internal sealed class EventListeners
{
    /// <summary>Handlers by event type; arrays are replaced, never mutated.</summary>
    private readonly Dictionary<string, Action<UiEvent>[]> byType = new(StringComparer.Ordinal);

    /// <summary>Registers a handler for the type.</summary>
    internal void Add(string type, Action<UiEvent> handler) => byType[type] = [.. byType.GetValueOrDefault(type) ?? [], handler];

    /// <summary>True when somebody listens to the type.</summary>
    internal bool Has(string type) => byType.ContainsKey(type);

    /// <summary>Removes one registration.</summary>
    internal void Remove(string type, Action<UiEvent> handler)
    {
        if (!byType.TryGetValue(type, out var handlers)) return;
        int index = Array.IndexOf(handlers, handler);
        if (index < 0) return;
        if (handlers.Length == 1) byType.Remove(type);
        else byType[type] = [.. handlers[..index], .. handlers[(index + 1)..]];
    }

    /// <summary>
    /// Calls the handlers registered when the event reached this element. One throwing handler is
    /// reported (HTML011, once per document) and skipped: the remaining handlers, and the engine's
    /// default action for the event, still run. Without this a throwing click/focus/input handler
    /// half-applies its own operation (checkbox not toggled, change swallowed, editing desynced).
    /// </summary>
    internal void Invoke(UiEvent uiEvent, Element owner)
    {
        if (!byType.TryGetValue(uiEvent.Type ?? "", out var handlers)) return;
        foreach (var handler in handlers)
        {
            try { handler(uiEvent); }
            // A listener may throw any exception type; contain it so the rest of the event still runs (control-flow exceptions excluded).
            catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { owner.OwnerDocument.ReportListenerThrow(uiEvent.Type ?? "", owner, ex); }
        }
    }
}
