#nullable enable
namespace HtmlUi.Dom;

/// <summary>Every HTML001-007 and HTML009 diagnostic text; the only place that knows codes, messages and hints.</summary>
internal sealed class HtmlReports
{
    private readonly DiagnosticBag bag;
    private readonly string source;
    private bool depthReported;

    /// <summary>Binds reports to one parse's bag and source name.</summary>
    internal HtmlReports(DiagnosticBag bag, string source)
    {
        this.bag = bag;
        this.source = source;
    }

    /// <summary>HTML001: an end tag with no matching open element.</summary>
    internal void UnmatchedEndTag(HtmlToken token) =>
        bag.Warn("HTML001", "Unmatched end tag </" + token.Tag + ">", "Remove it or add the matching start tag.", source, token.Line, token.Column);

    /// <summary>HTML009 (error): a comment or tag that never ends swallows the rest of the page.</summary>
    internal void CutOff(HtmlToken token)
    {
        string what = token.Kind == HtmlTokenKind.Comment ? "comment" : "tag <" + token.Tag;
        string hint = token.Kind == HtmlTokenKind.Comment ? "Write --> where it ends." : "Look for a missing quote or >.";
        bag.Error("HTML009", "The " + what + " never ends, so the rest of the page is missing", hint, source, token.Line, token.Column);
    }

    /// <summary>HTML009 (error): a raw-text element (style/script) that never ends swallows the rest of the page.</summary>
    internal void RawTextCutOff(string tag, int line, int column) =>
        bag.Error("HTML009", "The <" + tag + "> element never ends, so the rest of the page is missing", "Add </" + tag + ">.", source, line, column);

    /// <summary>HTML002: element still open at end of input.</summary>
    internal void UnclosedAtEnd(Element element) =>
        bag.Warn("HTML002", "Unclosed element <" + element.TagName + ">", "Add a closing </" + element.TagName + "> tag.", source, element.SourceLine, element.SourceColumn);

    /// <summary>HTML002: element closed implicitly by its parent's end tag.</summary>
    internal void ClosedByParent(Element element) =>
        bag.Warn("HTML002", "Unclosed element <" + element.TagName + ">", "It was closed implicitly by its parent.", source, element.SourceLine, element.SourceColumn);

    /// <summary>HTML002 once: nesting past 512 levels is flattened instead of crashing.</summary>
    internal void DepthLimit(HtmlToken token)
    {
        if (depthReported) return;
        depthReported = true;
        bag.Warn("HTML002", "Elements are nested deeper than 512; surplus elements were flattened.", "Reduce the nesting depth.", source, token.Line, token.Column);
    }

    /// <summary>HTML003: &lt;div/&gt; on a non-void element (browsers keep it open).</summary>
    internal void SelfClosingNonVoid(HtmlToken token) =>
        bag.Warn("HTML003", "Self-closing syntax on non-void element <" + token.Tag + ">", "Browsers treat <" + token.Tag + "/> as an open tag; use </" + token.Tag + "> to close it.", source, token.Line, token.Column);

    /// <summary>HTML004: a real HTML tag this engine lays out inline instead of properly.</summary>
    internal void NotSupported(HtmlToken token) =>
        bag.Warn("HTML004", "<" + token.Tag + "> is not supported", "It is laid out as an inline element; use div or span with CSS instead.", source, token.Line, token.Column);

    /// <summary>HTML004: a select that asks for more than one choice or for an open list.</summary>
    internal void UnsupportedSelect(HtmlToken token, string attribute) =>
        bag.Warn("HTML004", "\"" + attribute + "\" on <select> is not supported", "It works as a dropdown with one choice; use checkboxes for several.", source, token.Line, token.Column);

    /// <summary>HTML004: a tag name HTML does not know, with a nearest-name hint.</summary>
    internal void UnknownTag(HtmlToken token) =>
        bag.Warn("HTML004", "Unknown tag <" + token.Tag + ">", HtmlTags.UnknownTagHint(token.Tag), source, token.Line, token.Column);

    /// <summary>HTML005: the same id defined twice in this parse.</summary>
    internal void DuplicateId(string id, int firstLine, HtmlToken token) =>
        bag.Warn("HTML005", "Duplicate id \"" + id + "\"", "First defined on line " + firstLine + "; ids must be unique.", source, token.Line, token.Column);

    /// <summary>HTML005: a fragment id that already exists in the document.</summary>
    internal void DuplicateExistingId(string id, HtmlToken token) =>
        bag.Warn("HTML005", "Duplicate id \"" + id + "\"", "An element with this id already exists in the document; ids must be unique.", source, token.Line, token.Column);

    /// <summary>HTML006 (info): script content is kept as text but never runs.</summary>
    internal void ScriptIgnored(HtmlToken token) =>
        bag.Add(new Diagnostic { Severity = DiagnosticSeverity.Info, Code = "HTML006", Message = "<script> content is ignored", Hint = "Scripts do not run; put behaviour in a C# controller.", Source = source, Line = token.Line, Column = token.Column });

    /// <summary>HTML007 (info): an onclick-style attribute is never run.</summary>
    internal void EventAttribute(HtmlToken token, string name) =>
        bag.Add(new Diagnostic { Severity = DiagnosticSeverity.Info, Code = "HTML007", Message = "Event attribute \"" + name + "\" is not run", Hint = "Put behaviour in a C# controller.", Source = source, Line = token.Line, Column = token.Column });
}