#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Base of the document tree.</summary>
public abstract class Node
{
    private readonly List<Node> children = [];
    private int indexHint;

    /// <summary>A node belongs to a document from the start; only a document has none to name, because it is its own.</summary>
    private protected Node(Document? owner) => OwnerDocument = owner ?? (Document)this;

    /// <summary>Parent node (element or document), or null when detached.</summary>
    public Node? Parent { get; internal set; }

    /// <summary>Parent when it is an element; null for children of the document or detached nodes.</summary>
    public Element? ParentElement { get; internal set; }

    /// <summary>All child nodes (elements and text), in tree order. A snapshot: mutating it changes nothing.</summary>
    public IReadOnlyList<Node> Children => [.. children];

    /// <summary>The document that created this node or that it was moved to. A document is its own.</summary>
    public Document OwnerDocument { get; internal set; }

    /// <summary>1-based source line of the opening tag (or text run); 0 for nodes built by code.</summary>
    public int SourceLine { get; internal set; }

    /// <summary>True when this subtree carries a dir attribute that flips the reading direction.</summary>
    internal bool HasDir => this is Element element && element.HasAttribute("dir");

    /// <summary>1-based column of the opening tag (or of the text run), for precise diagnostics.</summary>
    public int SourceColumn { get; internal set; }

    /// <summary>Mutable child list for the parser and tree surgery in this assembly; page code uses <see cref="Children"/>.</summary>
    internal List<Node> ChildList => children;

    /// <summary>Position among the parent's children, or -1 when detached; remembered, so sibling walks stay linear.</summary>
    internal int IndexInParent
    {
        get
        {
            if (Parent == null) return -1;
            List<Node> siblings = Parent.children;
            for (int guess = Math.Max(0, indexHint - 1); guess <= Math.Min(siblings.Count - 1, indexHint + 2); guess++)
                if (guess < siblings.Count && ReferenceEquals(siblings[guess], this)) return indexHint = guess;
            return indexHint = siblings.IndexOf(this);
        }
    }

    internal void RememberIndex(int index) => indexHint = index;

    /// <summary>Grows whenever something in this node or below it changes that can change its size or what it shows. Layout keeps what did not.</summary>
    public int ContentVersion { get; private set; }

    /// <summary>Tells that the content of this node changed, and with it that of all nodes around it.</summary>
    public void MarkContentChanged()
    {
        for (Node? node = this; node != null; node = node.Parent) node.ContentVersion++;
    }

    /// <summary>Remembers a change of this node. Nodes outside the document are looked at when they enter it.</summary>
    private protected void Changed(DirtyKind flags)
    {
        if ((flags & (DirtyKind.Layout | DirtyKind.Structure)) != 0) MarkContentChanged();
        if (IsAttachedToDocument) OwnerDocument.Raise(flags);
    }

    /// <summary>Concatenated descendant text, matching the DOM accessor pages and game code expect.</summary>
    public virtual string TextContent
    {
        get
        {
            if (this is TextNode text) return text.Data ?? "";
            List<string> parts = [];
            CollectText(parts);
            return string.Concat(parts);
        }
        set
        {
            if (this is TextNode text) { text.Data = value; return; }
            string newValue = value ?? "";
            if (newValue.Length > 0 && children is [TextNode only])
            {
                only.Data = newValue;
                return;
            }
            if (newValue.Length == 0 && children.Count == 0) return;
            bool attached = IsAttachedToDocument;
            DetachAllChildren(attached);
            if (newValue.Length > 0)
            {
                var node = new TextNode(OwnerDocument) { Data = newValue, SourceLine = SourceLine };
                AttachFreshChild(children.Count, node);
            }
            Changed(DirtyKind.Structure);
        }
    }

    /// <summary>Gathers the data of every descendant text node, in tree order.</summary>
    private void CollectText(List<string> parts)
    {
        foreach (Node node in TreeWalk.From(this))
            if (node is TextNode text) parts.Add(text.Data ?? "");
    }

    /// <summary>Attaches a node as the last child, detaching it from any previous parent first.</summary>
    public void AppendChild(Node node) { InsertBefore(node, null); }

    /// <summary>Inserts a node before a reference child, or appends when the reference is null.</summary>
    public void InsertBefore(Node node, Node? reference) { InsertInternal(node, reference, -1); }

    /// <summary>Inserts at an explicit index, used by the parser and TextContent to avoid rescans.</summary>
    internal void InsertInternal(Node node, Node? reference, int index)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (ReferenceEquals(node, reference)) return;
        if (node is Document) throw new InvalidOperationException("Cannot insert a document node into the tree.");
        for (Node? p = this; p != null; p = p.Parent)
            if (ReferenceEquals(p, node))
                throw new InvalidOperationException("Cannot insert an ancestor into its own descendant.");
        if (reference != null && !children.Contains(reference))
            throw new InvalidOperationException("Reference node is not a child of this node.");

        node.Remove(); // Also takes its ids out of the document it leaves.

        int at;
        if (index >= 0) at = index;
        else if (reference == null) at = children.Count;
        else at = children.IndexOf(reference);

        AttachFreshChild(at, node);
        Changed(DirtyKind.Structure);
        SelectControl.OptionsChanged(this, node);
    }

    /// <summary>Removes a direct child from this node.</summary>
    public void RemoveChild(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        int index = children.IndexOf(node);
        if (index < 0) throw new InvalidOperationException("Node is not a child of this node.");
        bool attached = IsAttachedToDocument;
        DetachChildAt(index, attached);
        Changed(DirtyKind.Structure);
        SelectControl.OptionsChanged(this, null);
    }

    /// <summary>Removes this node from its parent.</summary>
    public void Remove()
    {
        Node? parent = Parent;
        if (parent == null) return;
        parent.DetachChildAt(IndexInParent, IsAttachedToDocument);
        parent.Changed(DirtyKind.Structure);
        SelectControl.OptionsChanged(parent, null);
    }

    /// <summary>Copies this node, optionally with its whole subtree.</summary>
    public abstract Node CloneNode(bool deep);

    /// <summary>Returns true when this node is reachable from its owner document root.</summary>
    public bool IsAttachedToDocument
    {
        get
        {
            Document doc = OwnerDocument;
            if (ReferenceEquals(this, doc)) return true;
            for (Node? n = this; n != null; n = n.Parent)
                if (ReferenceEquals(n, doc.Root)) return true;
            return false;
        }
    }

    /// <summary>Propagates the owner document into an adopted subtree so ids and dirty flags resolve.</summary>
    internal static void AdoptOwner(Node node, Document owner)
    {
        foreach (Node each in TreeWalk.From(node)) each.OwnerDocument = owner;
    }

    /// <summary>Attaches a node that currently has no parent: adopts it into this document and registers its ids when attached.</summary>
    internal void AttachFreshChild(int index, Node node)
    {
        AdoptOwner(node, OwnerDocument);
        node.Parent = this;
        node.ParentElement = this as Element;
        children.Insert(index, node);
        node.RememberIndex(index);
        if (node is Element el && IsAttachedToDocument) el.RegisterSubtreeIds();
    }

    /// <summary>Detaches the child at an index, unregistering its ids when it was part of the document.</summary>
    internal void DetachChildAt(int index, bool attached)
    {
        Node child = children[index];
        if (child is Element el && attached) el.UnregisterSubtreeIds();
        children.RemoveAt(index);
        child.Parent = null;
        child.ParentElement = null;
    }

    /// <summary>Detaches every child with ONE id-unregister pass (clearing N children is O(N), not O(N²)).</summary>
    internal void DetachAllChildren(bool attached)
    {
        if (children.Count == 0) return;
        if (attached)
        {
            var removed = new List<Element>();
            foreach (Node child in children)
                if (child is Element el) removed.Add(el);
            if (removed.Count > 0) OwnerDocument.Ids.UnregisterSubtrees(removed);
        }
        foreach (Node child in children)
        {
            child.Parent = null;
            child.ParentElement = null;
        }
        children.Clear();
    }
}
