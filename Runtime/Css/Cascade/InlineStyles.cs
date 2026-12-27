#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Compiles style attributes, each distinct text once; bounded LRU so churn cannot retain forever.</summary>
internal sealed class InlineStyles(DeclarationCompiler compiler, DiagnosticBag diagnostics)
{
    /// <summary>Hard cap on cached style texts.</summary>
    private const int MaxTexts = 1024;

    private readonly Dictionary<string, DeclarationBlock> blocks = new(StringComparer.Ordinal);
    private readonly LinkedList<string> order = [];
    private readonly Dictionary<string, LinkedListNode<string>> nodes = new(StringComparer.Ordinal);

    /// <summary>Resolves addresses in url(...) relative to the page.</summary>
    public Func<string, string>? ResolveUrl { get; set; }

    /// <summary>The declarations of the element's style attribute, or null without one.</summary>
    public DeclarationBlock? Of(Element element)
    {
        string? text = element.GetAttribute("style");
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (blocks.TryGetValue(text, out var block))
        {
            Touch(text);
            return block;
        }
        block = compiler.Compile(CssParser.ParseDeclarations(text, $"<{element.TagName} style>", element.SourceLine, diagnostics, ResolveUrl));
        Add(text, block);
        return block;
    }

    private void Touch(string text)
    {
        if (!nodes.TryGetValue(text, out var node)) return;
        order.Remove(node);
        nodes[text] = order.AddLast(text);
    }

    private void Add(string text, DeclarationBlock block)
    {
        while (blocks.Count >= MaxTexts && order.First is { } first)
        {
            string evict = first.Value;
            order.RemoveFirst();
            nodes.Remove(evict);
            blocks.Remove(evict);
        }
        blocks[text] = block;
        nodes[text] = order.AddLast(text);
    }
}
