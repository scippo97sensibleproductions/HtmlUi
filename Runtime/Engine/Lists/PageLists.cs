#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Connects an element of the page with a list of the game. Do it in Loaded: every reload makes a new page.</summary>
public static class PageLists
{
    /// <summary>The list each element belongs to, because two lists would remove each other's rows.</summary>
    private static readonly ElementData<object> Owners = new();

    /// <summary>
    /// Makes a list whose rows are copies of a template; its Update brings them in step with the items. The key tells
    /// which item is which, such as an id. Fill writes an item into its row, and runs again whenever the list is updated.
    /// What is in the container now is removed.
    /// </summary>
    public static PageList<TItem, TKey> AddList<TItem, TKey>(this UiPage page, string templateId, Element container, Func<TItem, TKey> key, Action<Element, TItem> fill)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(container);
        return Add(page, templateId, container, key, fill, null);
    }

    /// <summary>
    /// Like <see cref="AddList"/>, but only the rows near the visible part exist, for lists of hundreds or thousands of
    /// items. The container must scroll by itself. The row height is the distance in CSS px from one row to the next,
    /// so it includes a margin or gap, and it is the same for all rows.
    /// </summary>
    public static PageList<TItem, TKey> AddVirtualList<TItem, TKey>(this UiPage page, string templateId, Element container, float rowHeight, Func<TItem, TKey> key, Action<Element, TItem> fill)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(container);
        if (!float.IsFinite(rowHeight) || rowHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(rowHeight), rowHeight, "A virtual list needs the height of its rows in px.");
        return Add(page, templateId, container, key, fill, new RowWindow(container, rowHeight, () => page.ViewportHeight));
    }

    /// <summary>The nearest element around another one whose rows are a list, or null.</summary>
    internal static Element? ContainerAround(Element? element) => element?.ParentElement?.Closest(static at => Owners.Get(at) != null);

    private static PageList<TItem, TKey> Add<TItem, TKey>(UiPage page, string templateId, Element container, Func<TItem, TKey> key, Action<Element, TItem> fill, RowWindow? window)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(fill);
        if (container.OwnerDocument != page.Document) throw new InvalidOperationException($"{RowWindow.Name(container)} belongs to another page. After a reload, get the element from the new page.");
        if (Owners.Get(container) != null) throw new InvalidOperationException($"{RowWindow.Name(container)} already has a list. Keep that one and call its Update.");
        var list = new PageList<TItem, TKey>(page, page.CopyOfTemplate(templateId), container, key, fill, window);
        Owners.Set(container, list);
        container.TextContent = "";
        if (window != null) page.Follow(list);
        return list;
    }
}
