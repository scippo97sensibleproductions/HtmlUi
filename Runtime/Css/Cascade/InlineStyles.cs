#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Compiles style attributes, each distinct text once.</summary>
internal sealed class InlineStyles(DeclarationCompiler compiler, DiagnosticBag diagnostics)
{
    /// <summary>Code can write a new text every frame, so texts that were not used for this many new ones are dropped.</summary>
    private const int MaxTexts = 1024;

    private Dictionary<string, DeclarationBlock> blocks = [];
    private Dictionary<string, DeclarationBlock> older = [];

    /// <summary>Resolves addresses in url(...) relative to the page.</summary>
    public Func<string, string>? ResolveUrl { get; set; }

    /// <summary>The declarations of the element's style attribute, or null without one.</summary>
    public DeclarationBlock? Of(Element element)
    {
        string? text = element.GetAttribute("style");
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (blocks.TryGetValue(text, out var block)) return block;
        if (blocks.Count >= MaxTexts) (blocks, older) = ([], blocks);
        if (!older.TryGetValue(text, out block))
            block = compiler.Compile(CssParser.ParseDeclarations(text, $"<{element.TagName} style>", element.SourceLine, diagnostics, ResolveUrl));
        blocks.Add(text, block);
        return block;
    }
}
