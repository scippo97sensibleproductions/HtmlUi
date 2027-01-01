#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// Rows on the page that follow a list of the game (see <see cref="PageLists"/>). An item keeps its row for as long as
/// its key is in the list, and with it the focus, the text being edited and everything else the row remembers.
/// The list owns all children of its container.
/// </summary>
public sealed class PageList<TItem, TKey> : IPageRows where TKey : notnull
{
    /// <summary>Which item is which. Items that share a key are told apart by their order.</summary>
    private readonly record struct Identity(TKey Key, int Repeat);

    /// <summary>A built row, the item it was last filled with and the update that item came from.</summary>
    private sealed class Row(Element element, TItem item, int version)
    {
        public Element Element { get; } = element;
        public TItem Item { get; set; } = item;
        public int Version { get; set; } = version;
    }

    private readonly UiPage page;
    private readonly Element prototype;
    private readonly Element container;
    private readonly Func<TItem, TKey> key;
    private readonly Action<Element, TItem> fill;

    /// <summary>Which rows to build; null to build all.</summary>
    private readonly RowWindow? window;

    private List<TItem> items = [];
    private List<Identity> identities = [];
    private Dictionary<Identity, int> places = [];
    private Dictionary<Identity, Row> rows = [];

    /// <summary>Built rows in order, for checks after each layout.</summary>
    private List<(int Index, Element Row)> shown = [];

    /// <summary>Rows that are needed besides the window, until the focus moves.</summary>
    private readonly SortedSet<int> pinned = [];
    private int shownFocus = -1;
    /// <summary>Counts the updates. A row that was filled in an older one may show old content.</summary>
    private int version;

    /// <summary>Whether a row has a control, probed once per update instead of rebuilding the row for every probe.</summary>
    private readonly Dictionary<Identity, bool> controlProbe = [];
    private int probeVersion = -1;
    private bool isOld;
    private bool isBusy;
    private bool isRepeatReported;

    internal PageList(UiPage page, Element prototype, Element container, Func<TItem, TKey> key, Action<Element, TItem> fill, RowWindow? window)
        => (this.page, this.prototype, this.container, this.key, this.fill, this.window) = (page, prototype, container, key, fill, window);

    /// <summary>Number of items, whether or not their rows are built.</summary>
    public int Count => items.Count;

    /// <summary>
    /// Tells from the old and the new item of a row that the row need not be filled again. Without it every update fills
    /// all built rows, which is always right and changes only what is different. Use it only for items that never change
    /// themselves, such as records; an object that was changed in place is equal to itself.
    /// </summary>
    public Func<TItem, TItem, bool>? IsUnchanged { get; set; }

    /// <summary>
    /// Shows these items in this order: adds, removes, moves and fills only the rows that need it. When the row with the
    /// focus is removed, the row after it gets the focus, or else the one before it.
    /// </summary>
    public void Update(IEnumerable<TItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (isBusy) throw new InvalidOperationException("The fill code of a list must not update the same list.");
        List<TItem> newItems = [.. items];
        var (newIdentities, newPlaces) = Identify(newItems);

        var lost = FindLostFocus(newPlaces);
        var oldIdentities = identities;
        (this.items, identities, places) = (newItems, newIdentities, newPlaces);
        version++;
        pinned.Clear();
        int heir = lost is { } focus ? HeirOf(focus.Index, oldIdentities) : -1;
        if (heir >= 0) pinned.Add(heir);
        window?.Follow(Count);
        try { Render(); }
        // The fill callback may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { page.Document.ReportListenerThrow("fill", container, ex); return; }
        if (heir >= 0) HandFocusOver(heir, lost!.Value);
    }

    /// <summary>The row of an item, or null when there is no such item or its row is not built now. Do not keep it.</summary>
    public Element? RowOf(TKey key) => rows.GetValueOrDefault(new Identity(key, 0))?.Element;

    /// <summary>The item whose row an element is or is in, such as the target of an event; false outside all rows.</summary>
    public bool TryGetItem(Element? inside, [MaybeNullWhen(false)] out TItem item)
    {
        if (RowAround(inside) is { } found)
        {
            item = found.Row.Item;
            return true;
        }
        item = default;
        return false;
    }

    /// <summary>
    /// Runs an action with the present item when something in its row that matches the selector is clicked. Call it once,
    /// next to the creation of the list: a listener added in the fill code would be added again with each update.
    /// </summary>
    public void OnClick(string selector, Action<TItem> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var problems = new DiagnosticBag();
        var matcher = SelectorParser.Parse(selector ?? "", "", 1, problems);
        if (problems.Items.Count > 0) throw new ArgumentException($"\"{selector}\": {problems.Items[0].Message}. {problems.Items[0].Hint}", nameof(selector));
        container.AddEventListener("click", e =>
        {
            var hit = e.Target?.Closest(at => at == container || matcher.Matches(at));
            if (hit != container && TryGetItem(hit, out var item)) action(item);
        });
    }

    /// <summary>Scrolls just enough to show an item, and builds its row if needed; false when there is no such item, or before the first layout.</summary>
    public bool ScrollTo(TKey key)
    {
        if (Reach(key) is not { } row) return false;
        new ScrollController(page.Document).ScrollIntoView(row.GetBox());
        return true;
    }

    /// <summary>Gives the focus to the first control in the row of an item, or to the row itself; false when that is not possible.</summary>
    public bool Focus(TKey key) => Reach(key) is { } row && RowControls.At(row, 0) is { } control && page.Focus(control);

    /// <summary>Builds and lays out the row of an item wherever it is.</summary>
    private Element? Reach(TKey key)
    {
        if (!places.TryGetValue(new Identity(key, 0), out int index)) return null;
        if (window != null && pinned.Add(index)) Render();
        return page.LayOutRows() ? RowOf(key) : null;
    }

    /// <inheritdoc />
    bool IPageRows.Follow(bool isLaidOut)
    {
        if (window == null || isBusy || !container.IsAttachedToDocument) return false;
        if (isLaidOut) window.Check(shown, Count);
        int focused = FocusedIndex();
        if (focused != shownFocus) pinned.Clear();
        if (!window.Follow(Count) && focused == shownFocus && !isOld) return false;
        try { Render(); }
        // The fill callback may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { page.Document.ReportListenerThrow("fill", container, ex); return true; }
        return true;
    }

    /// <inheritdoc />
    bool IPageRows.PrepareStep()
    {
        if (window == null || !container.IsAttachedToDocument || FocusedIndex() is not (>= 0 and var focused)) return false;
        bool isNew = false;
        foreach (int step in (ReadOnlySpan<int>)[-1, 1])
            if (NextWithControl(focused + step, step) is >= 0 and var index && !rows.ContainsKey(identities[index])) isNew |= pinned.Add(index);
        if (isNew)
        {
            try { Render(); }
            // The fill callback may throw any exception type; contain it (control-flow exceptions excluded).
            catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { page.Document.ReportListenerThrow("fill", container, ex); }
        }
        return isNew;
    }

    /// <summary>Gives every item its identity, and reports keys that are there more than once.</summary>
    private (List<Identity> Identities, Dictionary<Identity, int> Places) Identify(List<TItem> all)
    {
        var found = new List<Identity>(all.Count);
        var at = new Dictionary<Identity, int>(all.Count);
        Dictionary<TKey, int>? repeats = null;
        foreach (var item in all)
        {
            TKey itemKey = key(item);
            if (itemKey == null) throw new InvalidOperationException("The key function of a list returned null; give every item a key that is not null, such as an id.");
            var identity = new Identity(itemKey, 0);
            if (at.ContainsKey(identity))
            {
                repeats ??= [];
                identity = identity with { Repeat = repeats[identity.Key] = repeats.GetValueOrDefault(identity.Key) + 1 };
                ReportRepeat(identity.Key);
            }
            at.Add(identity, found.Count);
            found.Add(identity);
        }
        return (found, at);
    }

    /// <summary>LIST001 once per list.</summary>
    private void ReportRepeat(TKey repeated)
    {
        if (isRepeatReported) return;
        isRepeatReported = true;
        page.Diagnostics.Warn("LIST001", $"the list {RowWindow.Name(container)} has several items with the key '{repeated}', so their rows can be mixed up when the list changes",
            "use a key that is different for every item, such as an id", "", container.SourceLine, container.SourceColumn);
    }

    /// <summary>Builds the rows that are needed, fills them and puts them in order.</summary>
    private void Render()
    {
        (isOld, isBusy) = (true, true); // When the fill code throws, the next frame tries again.
        try
        {
            shownFocus = FocusedIndex();
            var needed = Needed();
            var newRows = new Dictionary<Identity, Row>();
            foreach (int index in needed) newRows.Add(identities[index], Bring(index));
            rows = newRows;
            Element RowAt(int index) => newRows[identities[index]].Element;
            shown = [.. needed.Select(index => (index, RowAt(index)))];
            ChildOrder.Apply(container, window?.Arrange(needed, Count, RowAt) ?? [.. shown.Select(static row => row.Row)]);
            isOld = false;
        }
        finally { isBusy = false; }
    }

    /// <summary>
    /// The rows to build, in order: all, or the window, the row with the focus and what it can move to, and both ends,
    /// so that Tab enters a virtual list where it would enter a complete one.
    /// </summary>
    private IEnumerable<int> Needed()
    {
        if (window == null || Count == 0) return Enumerable.Range(0, Count);
        var needed = new SortedSet<int>(pinned) { 0, Count - 1 };
        needed.UnionWith(Enumerable.Range(window.First, window.End - window.First));
        if (shownFocus >= 0) needed.Add(shownFocus);
        return needed;
    }

    /// <summary>The row of an item, new or kept, filled with what the item is now.</summary>
    private Row Bring(int index)
    {
        var item = items[index];
        if (!rows.TryGetValue(identities[index], out var row)) return Build(item);
        if (row.Version == version) return row;
        if (IsUnchanged?.Invoke(row.Item, item) != true) FillKept(row.Element, item);
        (row.Item, row.Version) = (item, version);
        return row;
    }

    private Row Build(TItem item)
    {
        var element = (Element)prototype.CloneNode(deep: true);
        fill(element, item);
        return new Row(element, item, version);
    }

    /// <summary>What the player is typing or dragging wins over the value that the item still has.</summary>
    private void FillKept(Element row, TItem item)
    {
        var held = page.EditedField ?? (page.IsDragging ? page.FocusedElement : null);
        if (held?.Closest(at => at == row) == null)
        {
            fill(row, item);
            return;
        }
        string? value = held.GetAttribute("value");
        fill(row, item);
        held.SetAttribute("value", value);
    }

    /// <summary>The built row that contains an element.</summary>
    private (Identity Identity, Row Row)? RowAround(Element? inside)
    {
        for (var at = inside; at != null; at = at.ParentElement)
        {
            if (at.ParentElement != container) continue;
            foreach (var (identity, row) in rows)
                if (row.Element == at) return (identity, row);
            return null;
        }
        return null;
    }

    /// <summary>The place of the item whose row has the focus, or -1.</summary>
    private int FocusedIndex() => RowAround(page.FocusedElement) is { } found ? places.GetValueOrDefault(found.Identity, -1) : -1;

    /// <summary>The nearest row in a direction, this one included, that has a control; -1 when there is none.</summary>
    private int NextWithControl(int index, int step)
    {
        for (; index >= 0 && index < Count; index += step)
        {
            if (rows.TryGetValue(identities[index], out var existing))
            {
                if (RowControls.Any(existing.Element)) return index;
                continue;
            }
            if (ProbeHasControl(index)) return index;
        }
        return -1;
    }

    /// <summary>Where the focus was, when its item is not among the new ones.</summary>
    private LostFocus? FindLostFocus(Dictionary<Identity, int> newPlaces)
    {
        if (page.FocusedElement is not { } focused || RowAround(focused) is not { } found || newPlaces.ContainsKey(found.Identity)) return null;
        return new LostFocus(places[found.Identity], Math.Max(RowControls.Of(found.Row.Element).IndexOf(focused), 0),
            (focused.State & ElementState.FocusVisible) != 0, IsInView(found.Row.Element));
    }

    /// <summary>The focus of a removed row: the place of the row, the place of the control in it, and how it looked.</summary>
    private readonly record struct LostFocus(int Index, int Control, bool IsVisible, bool WasInView);

    /// <summary>The new place of the next item that stayed, else of the one before; with none, what is there now.</summary>
    private int HeirOf(int index, List<Identity> old)
    {
        for (int i = index + 1; i < old.Count; i++)
            if (places.TryGetValue(old[i], out int after) && HasControl(after)) return after;
        for (int i = index - 1; i >= 0; i--)
            if (places.TryGetValue(old[i], out int before) && HasControl(before)) return before;
        int start = Math.Min(index, Count - 1);
        int next = NextWithControl(start, 1);
        return next >= 0 ? next : NextWithControl(start, -1);
    }

    /// <summary>Asks a row as the new items make it, because the present one may still show the old item.</summary>
    private bool HasControl(int index) => ProbeHasControl(index);

    /// <summary>Builds a throwaway row to ask whether it has a control; asked once per item per update, then remembered.</summary>
    private bool ProbeHasControl(int index)
    {
        if (probeVersion != version) { controlProbe.Clear(); probeVersion = version; }
        Identity identity = identities[index];
        if (controlProbe.TryGetValue(identity, out bool known)) return known;
        bool has;
        try { has = RowControls.Any(Build(items[index]).Element); }
        // The fill callback may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { page.Document.ReportListenerThrow("fill", container, ex); has = false; }
        controlProbe[identity] = has;
        return has;
    }

    /// <summary>Focuses the same control in another row. A list that the player scrolled away from the focus stays where it is.</summary>
    private void HandFocusOver(int heir, LostFocus lost)
    {
        var row = rows[identities[heir]].Element;
        if (!page.LayOutRows() || RowControls.At(row, lost.Control) is not { } control) return;
        float? scroll = lost.WasInView ? null : container.GetBox()?.ScrollY;
        page.HandFocusTo(control, lost.IsVisible);
        if (scroll is { } position && container.GetBox() is { } box) new ScrollController(page.Document).ScrollTo(box, position, horizontal: false);
    }

    private bool IsInView(Element row)
        => row.GetBox() is not { } box || container.GetBox() is not { } list
            || box.Y + box.Height > list.ScrollY && box.Y < list.ScrollY + list.Border.Top + RowWindow.ViewOf(list);
}
