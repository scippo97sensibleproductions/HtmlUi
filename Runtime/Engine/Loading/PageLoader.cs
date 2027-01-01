#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Reads a page and the stylesheets it refers to.</summary>
internal sealed class PageLoader(IResourceLoader loader)
{
    private const int MaxChars = 10 * 1024 * 1024;
    private const string NotFoundHint = "paths start at the ui folder";
    private const string LinkHint = "check the href of <link>";

    /// <summary>Problems end up in the diagnostics of the document. A missing page gives a document that says so.</summary>
    public LoadedDocument Load(string path)
    {
        string safePath = path ?? "";
        var diagnostics = new DiagnosticBag();
        // A loader that throws, or claims success with null text, is a missing page — never a crash.
        string? html = null;
        try { if (loader.TryReadText(safePath, out string? read)) html = read; }
        // A loader may throw any exception type; contain it as a missing page (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { html = null; }
        if (html == null) html = NotFound(safePath, diagnostics);
        else html = ExpandIncludes(Limited(html, safePath, diagnostics), safePath, diagnostics, []);
        Document document = HtmlParser.Parse(html, safePath, diagnostics);
        if (document.Root == null) return new LoadedDocument(document, []);
        var stylesheets = new List<Stylesheet>();
        ApplyStylesheets(document, safePath, diagnostics, stylesheets);
        return new LoadedDocument(document, stylesheets);
    }

    /// <summary>Applies &lt;style&gt; and stylesheet &lt;link&gt;s in document order (templates excluded).</summary>
    private void ApplyStylesheets(Document document, string pagePath, DiagnosticBag diagnostics, List<Stylesheet> stylesheets)
    {
        var cache = new Dictionary<string, Stylesheet?>(StringComparer.Ordinal);
        foreach (Element element in document.Elements)
        {
            if (element.Closest(static e => e.TagName == "template") != null) continue; // A template is only a pattern for copies.
            if (element.TagName == "style") AddStyle(element, pagePath, diagnostics, stylesheets);
            else if (element.TagName == "link" && IsStylesheetLink(element))
                AddLink(element, pagePath, diagnostics, stylesheets, cache);
        }
    }

    /// <summary>Parses one &lt;style&gt; block with the page's line offset; media attributes are warned (LOAD004).</summary>
    private void AddStyle(Element element, string pagePath, DiagnosticBag diagnostics, List<Stylesheet> stylesheets)
    {
        if (element.HasAttribute("media"))
            diagnostics.Warn("LOAD004", "media attribute is not supported", "use @media inside the stylesheet", pagePath, element.SourceLine, element.SourceColumn);
        stylesheets.Add(CssParser.Parse(element.TextContent, pagePath, element.SourceLine, diagnostics,
            reference => PageAddress.Resolve(loader, pagePath, reference)));
    }

    /// <summary>Loads one linked stylesheet (cached by resolved address, web addresses refused).</summary>
    private void AddLink(Element element, string pagePath, DiagnosticBag diagnostics, List<Stylesheet> stylesheets, Dictionary<string, Stylesheet?> cache)
    {
        if (element.HasAttribute("media"))
            diagnostics.Warn("LOAD004", "media attribute is not supported", "use @media inside the stylesheet", pagePath, element.SourceLine, element.SourceColumn);
        string href = (element.GetAttribute("href") ?? "").Trim();
        if (href.Length == 0)
        {
            diagnostics.Error("LOAD001", "link without href", LinkHint, pagePath, element.SourceLine, element.SourceColumn);
            return;
        }
        if (HasScheme(href))
        {
            diagnostics.Warn("LOAD003", "stylesheets from the web are not loaded", "save the file next to the page", pagePath, element.SourceLine, element.SourceColumn);
            return;
        }
        string address = PageAddress.Resolve(loader, pagePath, href);
        if (!cache.TryGetValue(address, out Stylesheet? sheet))
        {
            sheet = ReadStylesheet(address, element.SourceLine, element.SourceColumn, pagePath, diagnostics);
            cache[address] = sheet;
        }
        if (sheet != null) stylesheets.Add(sheet);
    }

    /// <summary>Reads and parses one stylesheet file; a missing file is LOAD001 at the link.</summary>
    private Stylesheet? ReadStylesheet(string address, int line, int column, string pagePath, DiagnosticBag diagnostics)
    {
        string? css = null;
        try { if (loader.TryReadText(address, out string? read)) css = read; }
        // A loader may throw any exception type; contain it as a missing stylesheet (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { css = null; }
        if (css == null)
        {
            diagnostics.Error("LOAD001", $"stylesheet '{address}' not found", LinkHint, pagePath, line, column);
            return null;
        }
        return CssParser.Parse(Limited(css, address, diagnostics), address, 1, diagnostics, reference => PageAddress.Resolve(loader, address, reference));
    }

    private const int MaxIncludeDepth = 16;

    /// <summary>Splices &lt;include src="..."&gt; partials into the page text before parsing, recursively, relative to the file that names them.</summary>
    private string ExpandIncludes(string html, string pagePath, DiagnosticBag diagnostics, List<string> stack)
    {
        var result = new StringBuilder();
        int pos = 0;
        while (true)
        {
            int start = html.IndexOf("<include", pos, StringComparison.OrdinalIgnoreCase);
            if (start < 0) { result.Append(html, pos, html.Length - pos); break; }
            int tagEnd = html.IndexOf('>', start);
            if (tagEnd < 0) { result.Append(html, pos, html.Length - pos); break; }
            string tag = html[start..(tagEnd + 1)];
            if (!TryIncludeSource(tag, out string src))
            {
                result.Append(html, pos, tagEnd + 1 - pos);
                pos = tagEnd + 1;
                continue;
            }
            int spanEnd = tagEnd + 1;
            if (!tag.TrimEnd().EndsWith("/>", StringComparison.Ordinal))
            {
                int close = html.IndexOf("</include", tagEnd, StringComparison.OrdinalIgnoreCase);
                int closeEnd = close >= 0 ? html.IndexOf('>', close) : -1;
                if (closeEnd >= 0) spanEnd = closeEnd + 1;
            }
            result.Append(html, pos, start - pos);
            int line = 1;
            for (int i = 0; i < start; i++) if (html[i] == '\n') line++;
            result.Append(IncludeText(src, pagePath, line, diagnostics, stack));
            pos = spanEnd;
        }
        return result.ToString();
    }

    /// <summary>Reads one partial; a missing file, a web address, a cycle or too deep nesting leaves a LOAD diagnostic and no text.</summary>
    private string IncludeText(string src, string pagePath, int line, DiagnosticBag diagnostics, List<string> stack)
    {
        if (HasScheme(src))
        {
            diagnostics.Warn("LOAD003", "includes from the web are not loaded", "save the file next to the page", pagePath, line, 1);
            return "";
        }
        string address = PageAddress.Resolve(loader, pagePath, src);
        if (stack.Contains(address) || stack.Count >= MaxIncludeDepth)
        {
            diagnostics.Error("LOAD001", $"include '{address}' is cyclic or nested too deeply", "break the cycle between the partials", pagePath, line, 1);
            return "";
        }
        string? text = null;
        try { if (loader.TryReadText(address, out string? read)) text = read; }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { text = null; }
        if (text == null)
        {
            diagnostics.Error("LOAD001", $"include '{address}' not found", "check the src of <include>", pagePath, line, 1);
            return "";
        }
        stack.Add(address);
        string expanded;
        try { expanded = ExpandIncludes(Limited(text, address, diagnostics), address, diagnostics, stack); }
        finally { stack.RemoveAt(stack.Count - 1); }
        return expanded;
    }

    /// <summary>The src="..." of an include tag, quoted or bare; false when the tag has none.</summary>
    private static bool TryIncludeSource(string tag, out string src)
    {
        src = "";
        int at = tag.IndexOf("src", StringComparison.OrdinalIgnoreCase);
        if (at < 0) return false;
        int i = at + 3;
        while (i < tag.Length && char.IsWhiteSpace(tag[i])) i++;
        if (i >= tag.Length || tag[i] != '=') return false;
        i++;
        while (i < tag.Length && char.IsWhiteSpace(tag[i])) i++;
        if (i >= tag.Length) return false;
        if (tag[i] is '"' or '\'')
        {
            int close = tag.IndexOf(tag[i], i + 1);
            if (close < 0) return false;
            src = tag[(i + 1)..close];
        }
        else
        {
            int end = i;
            while (end < tag.Length && !char.IsWhiteSpace(tag[end]) && tag[end] is not ('>' or '/')) end++;
            src = tag[i..end];
        }
        return src.Length > 0;
    }

    /// <summary>Caps file length at 10M chars (LOAD005), tail cut so parsing stays bounded.</summary>
    private static string Limited(string text, string path, DiagnosticBag diagnostics)
    {
        if (text.Length <= MaxChars) return text;
        diagnostics.Error("LOAD005", $"'{path}' is too long, so its end is missing", "split it into files of less than 10 million characters", path, 1, 1);
        return text[..MaxChars];
    }

    /// <summary>True when rel lists "stylesheet" among its words.</summary>
    private static bool IsStylesheetLink(Element element)
    {
        string rel = element.GetAttribute("rel") ?? "";
        foreach (string word in rel.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            if (string.Equals(word, "stylesheet", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>True for scheme: hrefs (letters, then letters/digits/+/-/. before ':').</summary>
    private static bool HasScheme(string href)
    {
        int colon = href.IndexOf(':', System.StringComparison.Ordinal);
        if (colon <= 0) return false;
        if (!char.IsLetter(href[0])) return false;
        for (int i = 1; i < colon; i++)
            if (!char.IsLetterOrDigit(href[i]) && href[i] is not ('+' or '-' or '.')) return false;
        return Uri.TryCreate(href, UriKind.Absolute, out _);
    }

    /// <summary>LOAD001 plus a tiny readable page naming the missing path.</summary>
    private static string NotFound(string path, DiagnosticBag diagnostics)
    {
        diagnostics.Error("LOAD001", $"page '{path}' not found", NotFoundHint, path, 1, 1);
        var html = new StringBuilder();
        html.Append("""<!doctype html><html><head><title>Page not found</title></head><body style="background:#000;color:#f00">""");
        html.Append(HtmlSerializer.EscapeText(path));
        html.Append("</body></html>");
        return html.ToString();
    }
}
