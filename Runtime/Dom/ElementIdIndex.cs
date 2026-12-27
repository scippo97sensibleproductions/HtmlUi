#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace HtmlUi.Dom;

/// <summary>First-in-tree-order id lookup for one document; registration keeps the winner current.</summary>
internal sealed class ElementIdIndex
{
    /// <summary>Winning element per id (first in tree order).</summary>
    private readonly Dictionary<string, Element> byId = new(StringComparer.Ordinal);
    private readonly Func<Element?> rootProvider;

    internal ElementIdIndex(Func<Element?> rootProvider) => this.rootProvider = rootProvider;

    /// <summary>Finds the registered element, repairing the entry from a tree walk when stale.</summary>
    internal Element? Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (byId.TryGetValue(id, out Element? found) && found != null && IsAttached(found) && string.Equals(found.Id, id, StringComparison.Ordinal))
            return found;
        byId.Remove(id);
        Element? hit = FirstWithId(id);
        if (hit != null) byId[id] = hit;
        return hit;
    }

    /// <summary>Registers a subtree, keeping whichever element comes first in tree order.</summary>
    internal void RegisterSubtree(Element element)
    {
        foreach (Element each in TreeWalk.From(element)) Register(each);
    }

    /// <summary>Unregisters several subtrees with ONE promotion walk (clearing children stays linear).</summary>
    internal void UnregisterSubtrees(IEnumerable<Element> elements)
    {
        var removed = new HashSet<Element>();
        foreach (Element e in elements) removed.UnionWith(TreeWalk.From(e));
        if (removed.Count == 0) return;
        var freed = new HashSet<string>(StringComparer.Ordinal);
        foreach (Element el in removed)
        {
            string id = el.Id;
            if (id.Length == 0) continue;
            if (byId.TryGetValue(id, out Element? current) && ReferenceEquals(current, el))
            {
                byId.Remove(id);
                freed.Add(id);
            }
        }
        if (freed.Count == 0) return;
        PromoteReplacements(freed, removed);
    }

    /// <summary>Unregisters a subtree, promoting the next element carrying each freed id.</summary>
    internal void UnregisterSubtree(Element element)
    {
        var removed = new HashSet<Element>(TreeWalk.From(element));
        var freed = new HashSet<string>(StringComparer.Ordinal);
        foreach (Element el in removed)
        {
            string id = el.Id;
            if (id.Length == 0) continue;
            if (byId.TryGetValue(id, out Element? current) && ReferenceEquals(current, el))
            {
                byId.Remove(id);
                freed.Add(id);
            }
        }
        if (freed.Count == 0) return;
        PromoteReplacements(freed, removed);
    }

    /// <summary>One walk over the live tree filling each freed id with its next carrier.</summary>
    private void PromoteReplacements(HashSet<string> freed, HashSet<Element> excluded)
    {
        if (rootProvider() is not { } root) return;
        foreach (Element el in TreeWalk.From(root))
        {
            if (!excluded.Contains(el) && freed.Remove(el.Id)) byId[el.Id] = el;
            if (freed.Count == 0) return;
        }
    }

    /// <summary>Re-points a renamed element: releases the old id, claims the new one.</summary>
    internal void Rename(Element element, string oldId)
    {
        if (!string.IsNullOrEmpty(oldId) && byId.TryGetValue(oldId, out Element? current) && ReferenceEquals(current, element))
        {
            byId.Remove(oldId);
            Element? replacement = FirstWithId(oldId);
            if (replacement != null) byId[oldId] = replacement;
        }
        Register(element);
    }

    /// <summary>Reports whether the index knows the id; the index is the only source.</summary>
    internal bool ContainsId(string id) => !string.IsNullOrEmpty(id) && byId.ContainsKey(id);

    /// <summary>Claims an id for an attached element unless the current winner comes earlier in the tree.</summary>
    private void Register(Element element)
    {
        string id = element.Id;
        if (string.IsNullOrEmpty(id) || !IsAttached(element)) return;
        if (byId.TryGetValue(id, out Element? existing) && existing != null && IsAttached(existing)
            && !ReferenceEquals(existing, element) && string.Equals(existing.Id, id, StringComparison.Ordinal)
            && TreeComesFirst(existing, element)) return;
        byId[id] = element;
    }

    /// <summary>True when the element hangs under the document root right now.</summary>
    private bool IsAttached(Element element)
    {
        for (Node? n = element; n != null; n = n.Parent)
            if (ReferenceEquals(n, rootProvider())) return true;
        return false;
    }

    /// <summary>Compares two attached nodes where their ancestor chains part.</summary>
    private static bool TreeComesFirst(Node a, Node b)
    {
        int depthA = Depth(a), depthB = Depth(b);
        bool aIsShallower = depthA < depthB;
        for (; depthA > depthB; depthA--) a = a.Parent!;
        for (; depthB > depthA; depthB--) b = b.Parent!;
        if (ReferenceEquals(a, b)) return aIsShallower;
        for (; !ReferenceEquals(a.Parent, b.Parent); a = a.Parent!, b = b.Parent!) { }
        return a.IndexInParent < b.IndexInParent;
    }

    /// <summary>Distance from the root (ancestors above this node).</summary>
    private static int Depth(Node node)
    {
        int depth = 0;
        for (Node? n = node.Parent; n != null; n = n.Parent) depth++;
        return depth;
    }

    /// <summary>Tree-order scan for the first element carrying an id; used to repair stale entries.</summary>
    private Element? FirstWithId(string id)
        => rootProvider() is { } root ? TreeWalk.From(root).FirstOrDefault(e => e.Id == id) : null;
}
