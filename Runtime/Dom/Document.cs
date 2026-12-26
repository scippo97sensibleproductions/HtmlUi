#nullable enable

using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Owns the tree.</summary>
public sealed class Document : Node
{
    private DirtyFlags dirty;

    /// <summary>Creates an empty document. The parser fills in Root/Head/Body; a hand-built document stays empty until elements are attached.</summary>
    internal Document() : base(null)
    {
        // The index asks for the root lazily because the parser sets Root after constructing the document.
        Ids = new ElementIdIndex(() => Root);
    }

    /// <summary>Live id lookup for this document; kept in sync by attach/detach, never rebuilt by query.</summary>
    internal ElementIdIndex Ids { get; }

    /// <summary>The <c>&lt;html&gt;</c> element, or null before parsing created one.</summary>
    public Element? Root { get; internal set; }

    /// <summary>The <c>&lt;head&gt;</c> element, or null before parsing created one.</summary>
    public Element? Head { get; internal set; }

    /// <summary>The <c>&lt;body&gt;</c> element, or null before parsing created one.</summary>
    public Element? Body { get; internal set; }

    /// <summary>Work the frame pipeline still owes after the last change; see <see cref="DirtyFlags"/>.</summary>
    public DirtyFlags Dirty => dirty;

    /// <summary>Diagnostics sink for this document's parses and InnerHtml writes, so page problems surface.</summary>
    public DiagnosticBag Diagnostics { get; internal set; } = new DiagnosticBag();

    /// <summary>Grows whenever the whole page has to be laid out again.</summary>
    public int LayoutVersion { get; private set; }

    /// <summary>Asks for the whole page to be brought up to date again. Changes of the tree do so by themselves, for their part of it.</summary>
    public void Invalidate(DirtyFlags flags)
    {
        if ((flags & (DirtyFlags.Layout | DirtyFlags.Structure)) != 0) LayoutVersion++;
        Raise(flags);
    }

    /// <summary>Raises the given dirty bits; bits only ever grow until ClearDirty.</summary>
    internal void Raise(DirtyFlags flags) => dirty |= flags;

    /// <summary>Clears all dirty bits after the pipeline has consumed them.</summary>
    public void ClearDirty() => dirty = DirtyFlags.None;

    /// <summary>Finds the first element with the given id in tree order.</summary>
    public Element? GetElementById(string id) => Ids.Find(id);

    /// <summary>Creates a detached element owned by this document.</summary>
    public Element CreateElement(string tag)
    {
        var el = new Element(this);
        el.SetTagName(HtmlTags.NormalizeTag(tag));
        return el;
    }

    /// <summary>Creates a detached text node owned by this document.</summary>
    public TextNode CreateTextNode(string data)
    {
        var node = new TextNode(this);
        node.Data = data ?? "";
        return node;
    }

    /// <summary>Enumerates every element in tree order.</summary>
    public IEnumerable<Element> AllElements() => [.. Elements];

    /// <summary>Every element in tree order without a copy. Do not add or remove elements while going through it.</summary>
    public IEnumerable<Element> Elements => Root?.Subtree() ?? [];

    /// <summary>Documents are not cloned; callers clone the root element instead.</summary>
    public override Node CloneNode(bool deep) => throw new NotSupportedException("A Document cannot be cloned; clone its root element instead.");
}