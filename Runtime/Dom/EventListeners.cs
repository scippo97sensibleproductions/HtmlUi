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

    /// <summary>Calls the handlers that were registered when the event reached the element.</summary>
    internal void Invoke(UiEvent uiEvent)
    {
        if (!byType.TryGetValue(uiEvent.Type ?? "", out var handlers)) return;
        foreach (var handler in handlers) handler(uiEvent);
    }
}
