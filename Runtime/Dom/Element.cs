#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>An element node.</summary>
public sealed class Element : Node
{
    /// <summary>Attribute storage (the public Attributes view).</summary>
    private readonly AttributeMap attributes = new();

    /// <summary>Class names, kept in sync with the class attribute.</summary>
    private readonly ClassList classList = new();
    private EventListeners? listeners;
    private ElementState state = ElementState.None;
    private string tagName = "";

    internal Element(Document owner) : base(owner) => classList.Owner = this;

    /// <summary>Lower-case tag name, such as <c>button</c>. Unknown tags keep their name and lay out inline.</summary>
    public string TagName => tagName;

    /// <summary>The element's classes; adding or removing one writes through to the <c>class</c> attribute.</summary>
    public ClassList ClassList => classList;

    /// <summary>All attributes by lower-case name, in insertion order. Read-only; change them with the Set/Get methods.</summary>
    public IReadOnlyDictionary<string, string> Attributes => attributes;

    /// <summary>What other layers remember about this element, see <see cref="ElementData{T}"/>.</summary>
    internal (object Key, object? Value)[] Data { get; set; } = [];

    /// <summary>Sets the tag from author or API input: normalized, and <c>div</c> when the name is empty.</summary>
    internal void SetTagName(string tag)
    {
        tagName = HtmlTags.NormalizeTag(tag);
        if (tagName.Length == 0) tagName = "div";
    }

    internal void SetTagNameRaw(string tag) => tagName = tag ?? "";

    /// <summary>Element id, kept in sync with the id attribute in both directions.</summary>
    public string Id
    {
        get => attributes.TryGetValue("id", out string v) ? v : "";
        set => SetAttribute("id", value);
    }

    /// <summary>Pseudo-class state; setting the same value afterwards must not dirty the document.</summary>
    public ElementState State
    {
        get => state;
        set
        {
            if (state == value) return;
            state = value;
            Changed(DirtyKind.Style);
        }
    }

    /// <summary>The hidden attribute: a hidden element takes no space and gets no input.</summary>
    public bool Hidden
    {
        get => HasAttribute("hidden");
        set => ToggleAttribute("hidden", value);
    }

    /// <summary>First child that is an element, or null. Text nodes are skipped.</summary>
    public Element? FirstElementChild => ElementFrom(this, 0, 1);

    /// <summary>Previous sibling that is an element, or null when detached or first.</summary>
    public Element? PreviousElementSibling => Parent == null ? null : ElementFrom(Parent, IndexInParent - 1, -1);

    /// <summary>Next sibling that is an element, or null when detached or last.</summary>
    public Element? NextElementSibling => Parent == null ? null : ElementFrom(Parent, IndexInParent + 1, 1);

    /// <summary>Walks children from <paramref name="index"/> in <paramref name="step"/> direction to the next element.</summary>
    private static Element? ElementFrom(Node parent, int index, int step)
    {
        for (int i = index; i >= 0 && i < parent.ChildList.Count; i += step)
        {
            if (parent.ChildList[i] is not Element element) continue;
            element.RememberIndex(i);
            return element;
        }
        return null;
    }

    /// <summary>Child elements only, for tree walks that skip text nodes.</summary>
    public IEnumerable<Element> ChildElements
    {
        get
        {
            var elements = new List<Element>();
            foreach (Node child in ChildList)
                if (child is Element element) elements.Add(element);
            return elements;
        }
    }

    /// <summary>This element and every element inside it, in tree order. Do not add or remove elements while going through it.</summary>
    public IEnumerable<Element> Subtree() => TreeWalk.From(this);

    /// <summary>Setting parses an HTML fragment and replaces the children; the getter serialises them back out.</summary>
    public string InnerHtml
    {
        get => HtmlSerializer.SerializeChildren(this);
        set
        {
            Document owner = OwnerDocument;
            DetachAllChildren(IsAttachedToDocument);
            IReadOnlyList<Node> nodes = HtmlParser.ParseFragment(value ?? "", owner, "innerHTML", owner.Diagnostics);
            foreach (Node node in nodes) AttachFreshChild(ChildList.Count, node);
            Changed(DirtyKind.Structure);
            SelectControl.OptionsChanged(this, null);
        }
    }

    /// <summary>Returns an attribute value or null when absent, like the DOM.</summary>
    public string? GetAttribute(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        return attributes.TryGetValue(HtmlTags.ToLowerAscii(name), out string value) ? value : null;
    }

    /// <summary>Sets an attribute and marks style dirty only when the value changes.</summary>
    public void SetAttribute(string name, string? value) => SetAttributeCore(name, value);

    /// <summary>Removes an attribute if present.</summary>
    public void RemoveAttribute(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        SetAttributeCore(name, null);
    }

    /// <summary>Reports whether an attribute exists, regardless of its value.</summary>
    public bool HasAttribute(string name) =>
        !string.IsNullOrEmpty(name) && attributes.ContainsKey(HtmlTags.ToLowerAscii(name));

    /// <summary>Sets or clears a boolean attribute and reports the resulting presence.</summary>
    public bool ToggleAttribute(string name, bool present)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (present) { SetAttribute(name, ""); return true; }
        RemoveAttribute(name);
        return false;
    }

    /// <summary>Registers a bubbling listener for an event type.</summary>
    public void AddEventListener(string type, Action<UiEvent> handler)
    {
        if (type == null || handler == null) return;
        (listeners ??= new EventListeners()).Add(type, handler);
    }

    /// <summary>Removes a previously registered listener.</summary>
    public void RemoveEventListener(string type, Action<UiEvent> handler)
    {
        if (type == null || handler == null) return;
        listeners?.Remove(type, handler);
    }

    /// <summary>True when this element itself listens to an event type.</summary>
    internal bool HasListener(string type) => listeners?.Has(type) == true;

    /// <summary>Bubbles an event up the tree; returns false when the default was prevented.</summary>
    /// <remarks>
    /// A listener that dispatches an event while handling it recurses synchronously; past
    /// <see cref="Document.MaxDispatchDepth"/> nested dispatches the deeper ones are suppressed (see
    /// <see cref="Document.EnterDispatch"/>) so a looping listener degrades instead of overflowing the stack.
    /// </remarks>
    public bool DispatchEvent(UiEvent uiEvent)
    {
        if (uiEvent == null) return true;
        Document owner = OwnerDocument;
        if (!owner.EnterDispatch(uiEvent.Type ?? "", this)) return true;
        try
        {
            uiEvent.Target = this;
            uiEvent.ResetForDispatch();
            // The way up is fixed before the first handler runs, because a handler may remove this element.
            var path = new List<Element>();
            for (var at = this; at != null; at = uiEvent.Bubbles ? at.ParentElement : null) path.Add(at);
            foreach (var current in path)
            {
                uiEvent.CurrentTarget = current;
                current.listeners?.Invoke(uiEvent, current);
                if (uiEvent.PropagationStopped) break;
            }
            uiEvent.CurrentTarget = null;
            return !uiEvent.DefaultPrevented;
        }
        finally
        {
            // The depth must come back down even when a listener throws, or every later dispatch is refused.
            uiEvent.CurrentTarget = null;
            owner.ExitDispatch();
        }
    }

    /// <summary>Runs an action on every click, no matter whether it came from a pointer, a key or a gamepad. A null action is ignored.</summary>
    public void OnClick(Action action)
    {
        if (action != null) AddEventListener("click", _ => action());
    }

    /// <summary>Walks self and ancestors for the first element matching the predicate.</summary>
    public Element? Closest(Func<Element, bool> predicate)
    {
        if (predicate == null) return null;
        for (Element? el = this; el != null; el = el.ParentElement)
        {
            if (predicate(el)) return el;
            if (ReferenceEquals(el.ParentElement, el)) break;
        }
        return null;
    }

    /// <summary>Copies tag and attributes; children only when deep is true; listeners and transient state do not travel.</summary>
    public override Node CloneNode(bool deep)
    {
        var clone = new Element(OwnerDocument) { SourceLine = SourceLine, SourceColumn = SourceColumn };
        clone.SetTagNameRaw(TagName);
        attributes.CopyTo(clone.attributes);
        clone.classList.ReplaceFromAttribute(GetAttribute("class") ?? "");
        clone.state = state & (ElementState.Disabled | ElementState.Checked);
        if (!deep) return clone;
        foreach (Node child in ChildList)
        {
            Node childClone = child.CloneNode(true);
            AdoptOwner(childClone, clone.OwnerDocument);
            childClone.Parent = clone;
            childClone.ParentElement = clone;
            childClone.RememberIndex(clone.ChildList.Count);
            clone.ChildList.Add(childClone);
        }
        return clone;
    }

    /// <summary>Stores or removes an attribute and raises the right dirty bits; no-op when the value did not change.</summary>
    /// <remarks>Content attributes (<c>value</c>, <c>type</c>, <c>src</c>, …) also mark layout dirty, because they can resize the box.</remarks>
    internal void SetAttributeCore(string name, string? value)
    {
        if (string.IsNullOrEmpty(name)) return;
        string key = HtmlTags.ToLowerAscii(name);
        attributes.TryGetValue(key, out string? oldValue);
        bool changed = value == null ? attributes.Remove(key) : attributes.Set(key, value);
        if (!changed) return;
        OnAttributeChanged(key, oldValue);
        // "class" is normalized on store ("  a   b  " -> "a b"); if that yields the previous
        // normalized value, nothing actually changed and the document must not go dirty.
        if (key == "class" && string.Equals(oldValue ?? "", GetAttribute("class") ?? "", StringComparison.Ordinal)) return;
        Changed(IsContent(key) ? DirtyKind.Style | DirtyKind.Layout : DirtyKind.Style);
    }

    /// <summary>Attributes that change what an element shows, whatever its styles are.</summary>
    private static bool IsContent(string attribute) => attribute is "value" or "placeholder" or "type" or "src" or "width" or "height";

    /// <summary>Updates whatever mirrors a changed attribute; runs once per real change.</summary>
    private void OnAttributeChanged(string key, string? oldValue)
    {
        if (key == "id")
        {
            if (IsAttachedToDocument)
                OwnerDocument.Ids.Rename(this, oldValue ?? "");
            return;
        }
        if (key == "class")
        {
            classList.ReplaceFromAttribute(GetAttribute("class") ?? "");
            StoreClassAttribute();
            return;
        }
        if (key == "disabled") SetStateBit(ElementState.Disabled, HasAttribute("disabled"));
        if (key == "checked") SetStateBit(ElementState.Checked, HasAttribute("checked"));
        if (key is "value" or "selected" or "disabled") SelectControl.AttributeChanged(this, key);
    }

    /// <summary>Write-through for ClassList: stores the joined names, or removes the attribute when empty.</summary>
    internal void SetClassAttributeFromList()
    {
        if (StoreClassAttribute()) Changed(DirtyKind.Style);
    }

    /// <summary>Stores the class list as the attribute; false when nothing changed.</summary>
    private bool StoreClassAttribute()
    {
        string joined = string.Join(" ", classList.Names);
        if (joined.Length == 0) return attributes.Remove("class");
        return attributes.Set("class", joined);
    }

    /// <summary>Parse-time attribute write: the first occurrence on a tag wins.</summary>
    internal void SetAttributeFromParse(string name, string value)
    {
        if (HasAttribute(name)) return;
        SetAttributeCore(name, value);
    }

    /// <summary>Sets or clears one state bit; marks style dirty only on a real change.</summary>
    internal void SetStateBit(ElementState bit, bool present)
    {
        ElementState next = present ? state | bit : state & ~bit;
        if (next == state) return;
        state = next;
        Changed(DirtyKind.Style);
    }

    /// <summary>Registers this subtree's ids with the owner document; called when the subtree enters the document.</summary>
    internal void RegisterSubtreeIds() => OwnerDocument.Ids.RegisterSubtree(this);

    /// <summary>Removes this subtree's ids from the owner document; called when the subtree leaves it.</summary>
    internal void UnregisterSubtreeIds() => OwnerDocument.Ids.UnregisterSubtree(this);

    /// <summary>Re-derives the Disabled/Checked bits from the attributes, used after cloning.</summary>
    internal void BumpStateFromAttributes()
    {
        if (HasAttribute("disabled")) state |= ElementState.Disabled;
        if (HasAttribute("checked")) state |= ElementState.Checked;
    }
}
