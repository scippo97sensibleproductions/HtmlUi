#nullable enable

using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Tag-name facts from Documentation~/architecture.md section 6.</summary>
internal static class HtmlTags
{
    /// <summary>Exactly the tags section 6 supports (plus html/head/body/script handling).</summary>
    internal static readonly string[] Supported = new string[]
    {
        "html", "head", "title", "meta", "link", "style", "body",
        "div", "span", "p", "h1", "h2", "h3", "h4", "h5", "h6",
        "a", "button", "img", "input", "label", "ul", "ol", "li",
        "section", "header", "footer", "main", "nav", "article", "aside",
        "strong", "b", "em", "i", "u", "s", "small", "br", "hr",
        "form", "dialog", "progress", "meter", "template", "script", "select", "option", "optgroup", "details", "summary", "textarea", "svg",
        "table", "caption", "thead", "tbody", "tfoot", "tr", "td", "th",
        "rect", "circle", "ellipse", "line", "polyline", "polygon", "path", "g", "defs", "use"
    };

    /// <summary>Real HTML tags the engine does not support yet; they warn HTML004 with a not-supported hint.</summary>
    internal static readonly string[] Recognised = new string[]
    {
        "address", "blockquote", "canvas", "cite", "code", "data", "dd", "dfn",
        "dl", "dt", "fieldset", "figcaption", "figure", "hgroup", "kbd", "legend", "mark",
        "menu", "noscript", "object", "output", "pre", "q", "ruby",
        "rt", "rp", "samp", "search", "slot", "sub", "sup",
        "time", "var", "video", "audio", "math", "iframe",
        "map", "area", "col", "embed", "source", "wbr"
    };

    /// <summary>Tags with real layout support.</summary>
    private static readonly HashSet<string> SupportedSet = new(Supported, StringComparer.Ordinal);

    /// <summary>Real HTML tags without support (reported, laid out inline).</summary>
    private static readonly HashSet<string> RecognisedSet = new(Recognised, StringComparer.Ordinal);
    private static readonly HashSet<string> VoidSet = ["area", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "wbr"];

    /// <summary>Shape tags that are empty in SVG (a self-closing form is normal there, not an error).</summary>
    private static readonly HashSet<string> SvgEmptySet = ["rect", "circle", "ellipse", "line", "polyline", "polygon", "path", "use"];
    private static readonly HashSet<string> HeadOnlySet = ["title", "meta", "link", "style"];
    private static readonly HashSet<string> BlockSet = ["address", "article", "aside", "blockquote", "div", "dl", "fieldset", "figure", "footer", "form", "h1", "h2", "h3", "h4", "h5", "h6", "header", "hr", "main", "nav", "ol", "p", "pre", "section", "table", "ul"];

    /// <summary>Lowercases a tag name and trims whitespace; empty input becomes an empty string, never null.</summary>
    internal static string NormalizeTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return "";
        return ToLowerAscii(tag.Trim());
    }

    /// <summary>Folds A-Z to lower case without the locale; other characters stay as written (CA1308).</summary>
    internal static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    internal static bool IsSupported(string tag) { return tag != null && SupportedSet.Contains(tag); }
    internal static bool IsRecognised(string tag) { return tag != null && RecognisedSet.Contains(tag); }
    internal static bool IsVoid(string tag) { return tag != null && VoidSet.Contains(tag); }
    internal static bool IsSvgEmpty(string tag) { return tag != null && SvgEmptySet.Contains(tag); }
    internal static bool IsHeadOnly(string tag) { return tag != null && HeadOnlySet.Contains(tag); }
    internal static bool IsBlock(string tag) { return tag != null && BlockSet.Contains(tag); }
    internal static bool IsRawText(string tag) { return tag == "style" || tag == "script"; }

    /// <summary>What to write instead of an unknown tag.</summary>
    internal static string UnknownTagHint(string tag) => NameSuggestion.Best(tag, Supported) is { } meant
        ? $"Did you mean <{meant}>?"
        : "Common tags: div span p a button img ul li section header footer h1 h2 h3 input label";
}
