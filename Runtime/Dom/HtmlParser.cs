#nullable enable

using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Turns page HTML into a Document; malformed input becomes diagnostics, never exceptions.</summary>
public static class HtmlParser
{
    /// <summary>Parses a full page, always yielding html/head/body so later layers can assume them.</summary>
    public static Document Parse(string html, string source, DiagnosticBag diagnostics)
    {
        var doc = new Document { SourceLine = 1 };
        DiagnosticBag bag = diagnostics ?? doc.Diagnostics;
        doc.Diagnostics = bag;
        var container = new Element(doc);
        var builder = new HtmlTreeBuilder(doc, bag, source ?? "", true, container);
        builder.Build(html ?? "");
        doc.ClearDirty();
        if (doc.Root != null) doc.Root.RegisterSubtreeIds();
        return doc;
    }

    /// <summary>Parses a fragment (innerHTML) into detached nodes owned by the given document.</summary>
    public static IReadOnlyList<Node> ParseFragment(string html, Document owner, string source, DiagnosticBag diagnostics)
    {
        List<Node> nodes = [];
        if (owner == null) return nodes;
        DiagnosticBag bag = diagnostics ?? new DiagnosticBag();
        var container = new Element(owner);
        var builder = new HtmlTreeBuilder(owner, bag, source ?? "", false, container);
        builder.Build(html ?? "");
        nodes.AddRange(container.ChildList);
        foreach (Node node in nodes) { node.Parent = null; node.ParentElement = null; }
        container.ChildList.Clear();
        return nodes;
    }
}