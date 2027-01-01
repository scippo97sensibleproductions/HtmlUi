#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Turns tokens into a tree rooted at one container.</summary>
internal sealed class HtmlTreeBuilder
{
    private const int MaxDepth = 512;

    private readonly Document document;
    private readonly HtmlReports reports;
    private readonly DuplicateIds duplicateIds;
    /// <summary>Stack of currently open elements.</summary>
    private readonly OpenElements open = new();
    private readonly Element container;
    private readonly PageSkeleton? skeleton;

    /// <summary>Tag names flattened by the depth cap, whose end tags must be swallowed.</summary>
    private readonly List<string> flattened = [];

    /// <summary>Selects of this parse; which option each one shows is clear only when all options are there.</summary>
    private readonly List<Element> selects = [];

    /// <summary>Current token stream; replaced per Build.</summary>
    private HtmlTokenizer tokens = new("");

    /// <summary>Prepares a builder. With <paramref name="fullDocument"/> it also maintains the html/head/body skeleton; fragments build straight under <paramref name="container"/>.</summary>
    internal HtmlTreeBuilder(Document document, DiagnosticBag bag, string source, bool fullDocument, Element container)
    {
        this.document = document;
        reports = new HtmlReports(bag, source);
        duplicateIds = new DuplicateIds(document.Ids);
        this.container = container;
        if (fullDocument)
        {
            skeleton = new PageSkeleton(document, this);
            skeleton.Init(open);
        }
    }

    /// <summary>Creates an element that keeps its tag verbatim (already normalized) and its source position for diagnostics.</summary>
    internal Element CreateElement(string tag, int line, int column)
    {
        var el = new Element(document) { SourceLine = line, SourceColumn = column };
        el.SetTagNameRaw(tag);
        return el;
    }

    /// <summary>Parse-time attach without dirty-flag bookkeeping: the document is still being built, so nothing needs invalidating.</summary>
    internal static void AppendChildTo(Node node, Node parent)
    {
        node.RememberIndex(parent.ChildList.Count);
        parent.ChildList.Add(node);
        node.Parent = parent;
        node.ParentElement = parent as Element;
    }

    /// <summary>Builds the tree under the container, consuming tokens until end of input.</summary>
    internal void Build(string html)
    {
        tokens = new HtmlTokenizer(html);
        while (tokens.Next() is { } tok)
        {
            if (tok.IsCutOff) reports.CutOff(tok);
            if (tok.Kind == HtmlTokenKind.Text) HandleText(tok);
            else if (tok.Kind == HtmlTokenKind.StartTag) HandleStart(tok);
            else if (tok.Kind == HtmlTokenKind.EndTag) HandleEnd(tok);
        }
        WarnOpenAtEnd();
        open.Clear();
        foreach (var select in selects) SelectControl.Sync(select);
    }

    /// <summary>Creates a text node owned by the document, stamped with its source line.</summary>
    private TextNode CreateText(string data, int line)
    {
        var node = new TextNode(document) { SourceLine = line };
        node.Data = data;
        return node;
    }

    /// <summary>Attaches a text run to the open element; text stranded under html/head starts the body instead.</summary>
    private void HandleText(HtmlToken tok)
    {
        string text = tok.Text ?? "";
        if (text.Length == 0) return;
        Element? cur = open.Current;
        if (skeleton != null && (ReferenceEquals(cur, skeleton.HtmlEl) || ReferenceEquals(cur, skeleton.HeadEl)))
        {
            if (IsAllWhitespace(text)) return;
            Element body = skeleton.EnsureBody(tok.Line);
            if (!open.Contains(body)) open.Push(body);
            skeleton.MarkBodyStarted();
            AppendChildTo(CreateText(text, tok.Line), body);
            return;
        }
        AppendChildTo(CreateText(text, tok.Line), cur ?? container);
    }

    /// <summary>True when every character is whitespace; such runs between head elements carry no meaning.</summary>
    private static bool IsAllWhitespace(string text)
    {
        foreach (char c in text)
            if (!char.IsWhiteSpace(c)) return false;
        return true;
    }

    /// <summary>Closes the element at an index and everything above it, reporting unclosed inner elements.</summary>
    private void PopTo(int index, bool warnInner)
    {
        foreach (Element el in open.Above(index))
            if (warnInner && !IsSkeleton(el)) reports.ClosedByParent(el);
        open.PopAt(index);
    }

    /// <summary>True for the html/head/body skeleton elements, which are never reported as unclosed.</summary>
    private bool IsSkeleton(Element el) => skeleton != null && skeleton.IsSkeleton(el);

    /// <summary>Reports every element still open at end of input.</summary>
    private void WarnOpenAtEnd() { foreach (Element el in open.AllInnermostFirst()) if (!IsSkeleton(el)) reports.UnclosedAtEnd(el); }

    /// <summary>Closes the named open element (and anything above it); unmatched end tags are reported and ignored.</summary>
    private void HandleEnd(HtmlToken tok)
    {
        string tag = HtmlTags.NormalizeTag(tok.Tag);
        if (tag.Length == 0) return;
        // Elements beyond the depth limit are not open, but their end tags still arrive.
        int flat = flattened.LastIndexOf(tag);
        if (flat >= 0) { flattened.RemoveRange(flat, flattened.Count - flat); return; }
        if (tag is "body" or "html")
        {
            if (skeleton != null)
            {
                Element? target = tag == "body" ? skeleton.BodyEl : skeleton.HtmlEl;
                int skelAt = target != null ? open.IndexOf(target) : -1;
                if (skelAt >= 0) PopTo(skelAt, warnInner: true);
                else
                {
                    // Stray end tag with nothing open to close: report and keep <html> on the stack.
                    reports.UnmatchedEndTag(tok);
                }
                return;
            }
            PopTo(0, warnInner: true);
            open.Clear();
            return;
        }
        if (tag == "head" && skeleton?.HeadEl is { } headEl)
        {
            int hi = open.IndexOf(headEl);
            if (hi >= 0) PopTo(hi, warnInner: true);
            else reports.UnmatchedEndTag(tok);
            return;
        }
        int at = open.IndexOfTag(tag);
        if (at >= 0)
        {
            flattened.Clear();
            PopTo(at, warnInner: true);
            return;
        }
        reports.UnmatchedEndTag(tok);
    }

    /// <summary>Chooses the parent for a start tag in a full document: head-only tags go to head, everything else to the open element or body.</summary>
    private Element RouteParent(PageSkeleton skel, string tag, int line)
    {
        if (HtmlTags.IsHeadOnly(tag) && !skel.BodyStarted)
        {
            Element head = skel.EnsureHead(line);
            if (!open.Contains(head)) open.Push(head);
            return head;
        }
        Element? cur = open.Current;
        bool atRoot = ReferenceEquals(cur, skel.HtmlEl);
        bool inHead = ReferenceEquals(cur, skel.HeadEl) && !HtmlTags.IsHeadOnly(tag);
        if (cur == null || atRoot || inHead)
        {
            Element body = skel.EnsureBody(line);
            if (!open.Contains(body)) open.Push(body);
            skel.MarkBodyStarted();
            return body;
        }
        return cur;
    }

    /// <summary>The parent a new element attaches to: the open element in a fragment, the skeleton-routed one in a document.</summary>
    private Element ParentFor(string tag, int line) => skeleton == null ? open.Current ?? container : RouteParent(skeleton, tag, line);

    /// <summary>Finds the skeleton element for html/head/body, or null for ordinary elements.</summary>
    private Element? SkeletonElementFor(string tag, HtmlToken tok)
    {
        if (skeleton == null) return null;
        Element? el = tag switch
        {
            "html" => document.Root,
            "head" => skeleton.EnsureHead(tok.Line),
            "body" => skeleton.EnsureBody(tok.Line),
            _ => null
        };
        if (el == null) return null;
        ApplyAttributes(el, tok);
        el.SourceLine = tok.Line;
        el.SourceColumn = tok.Column;
        if (tag == "body") skeleton.MarkBodyStarted();
        if (tag != "html" && !open.Contains(el)) open.Push(el);
        return el;
    }

    /// <summary>Handles a start tag: skeleton routing, script skipping, void elements, implied closes, then attach.</summary>
    private void HandleStart(HtmlToken tok)
    {
        string tag = HtmlTags.NormalizeTag(tok.Tag);
        if (tag.Length == 0) return;
        if (SkeletonElementFor(tag, tok) != null) return;
        if (skeleton == null && tag is "html" or "head" or "body") return;

        if (tag == "script") { HandleScript(tok); return; }
        if (HtmlTags.IsRecognised(tag)) reports.NotSupported(tok);
        else if (!HtmlTags.IsSupported(tag)) reports.UnknownTag(tok);

        if (HtmlTags.IsVoid(tag) || HtmlTags.IsSvgEmpty(tag) && tok.SelfClosing)
        {
            open.ApplyImpliedClose(tag);
            Element voidEl = CreateElement(tag, tok.Line, tok.Column);
            ApplyAttributes(voidEl, tok);
            CheckIds(voidEl, tok);
            AppendChildTo(voidEl, ParentFor(tag, tok.Line));
            return;
        }

        if (tok.SelfClosing) reports.SelfClosingNonVoid(tok);
        open.ApplyImpliedClose(tag);
        Element el = CreateElement(tag, tok.Line, tok.Column);
        ApplyAttributes(el, tok);
        CheckIds(el, tok);
        if (FormControls.IsSelect(el)) NoteSelect(el, tok);
        Attach(el, tok);
    }

    /// <summary>Remembers a select and reports what it asks for in vain.</summary>
    private void NoteSelect(Element select, HtmlToken tok)
    {
        selects.Add(select);
        if (select.HasAttribute("multiple")) reports.UnsupportedSelect(tok, "multiple");
        if (FormControls.NumberOf(select, "size") > 1) reports.UnsupportedSelect(tok, "size");
    }

    /// <summary>Attaches a new open element, flattening it under the depth cap instead of nesting deeper past 512 levels.</summary>
    private void Attach(Element el, HtmlToken tok)
    {
        if (open.Count >= MaxDepth && open.At(MaxDepth - 1) is { } cap)
        {
            reports.DepthLimit(tok);
            if (!HtmlTags.IsRawText(el.TagName)) flattened.Add(el.TagName);
            AppendChildTo(el, cap);
            if (HtmlTags.IsRawText(el.TagName) && !tok.SelfClosing) ReadRawTextInto(el);
            return;
        }
        AppendChildTo(el, ParentFor(el.TagName, tok.Line));
        if (HtmlTags.IsRawText(el.TagName))
        {
            if (!tok.SelfClosing) ReadRawTextInto(el);
            return;
        }
        open.Push(el);
    }

    /// <summary>Keeps a script element in the tree (so its text is available) but never runs it; content is read as raw text.</summary>
    private void HandleScript(HtmlToken tok)
    {
        reports.ScriptIgnored(tok);
        var scriptEl = CreateElement("script", tok.Line, tok.Column);
        ApplyAttributes(scriptEl, tok);
        CheckIds(scriptEl, tok);
        AppendChildTo(scriptEl, ParentFor("script", tok.Line));
        if (tok.SelfClosing)
        {
            reports.SelfClosingNonVoid(tok);
            return;
        }
        ReadRawTextInto(scriptEl);
    }

    /// <summary>Reads the raw-text content of a style/script element up to its end tag and attaches it as one text node.</summary>
    private void ReadRawTextInto(Element el)
    {
        string raw = tokens.ReadRawText(el.TagName, out int rawLine, out _, out bool closed);
        if (!closed) reports.RawTextCutOff(el.TagName, el.SourceLine, el.SourceColumn);
        if (raw.Length > 0) AppendChildTo(CreateText(raw, rawLine), el);
    }

    /// <summary>Copies token attributes onto the element (first occurrence wins), reporting inline event handlers.</summary>
    private void ApplyAttributes(Element el, HtmlToken tok)
    {
        if (tok.Attributes == null) return;
        foreach (var kv in tok.Attributes)
        {
            string name = HtmlTags.ToLowerAscii(kv.Key ?? "");
            if (name.Length == 0) continue;
            if (name.StartsWith("on", StringComparison.Ordinal) && name.Length > 2)
                reports.EventAttribute(tok, name);
            el.SetAttributeFromParse(name, kv.Value ?? "");
        }
        el.BumpStateFromAttributes();
    }

    /// <summary>Reports an id that is already used in this parse, or already present in the document (fragment case).</summary>
    private void CheckIds(Element el, HtmlToken tok)
    {
        string id = el.GetAttribute("id") ?? "";
        if (id.Length == 0) return;
        int first = duplicateIds.Check(id);
        if (first >= 0)
        {
            reports.DuplicateId(id, first, tok);
            return;
        }
        if (duplicateIds.ExistsInDocument(id))
        {
            reports.DuplicateExistingId(id, tok);
            duplicateIds.Remember(id, tok.Line);
            return;
        }
        duplicateIds.Remember(id, tok.Line);
    }
}
