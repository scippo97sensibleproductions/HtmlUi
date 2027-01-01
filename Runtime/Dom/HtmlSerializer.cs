#nullable enable
using System.Collections.Generic;
using System.Text;

namespace HtmlUi.Dom;

/// <summary>Writes a subtree back to HTML so InnerHtml reads get the same markup they set when possible.</summary>
internal static class HtmlSerializer
{
    /// <summary>Serialises the children of a node, escaping text and attribute values.</summary>
    internal static string SerializeChildren(Node node)
    {
        var sb = new StringBuilder();
        if (node == null) return "";
        List<Node> children = node.ChildList;
        for (int i = 0; i < children.Count; i++) Serialize(children[i], sb);
        return sb.ToString();
    }

    /// <summary>Appends one node as markup; raw-text elements (style/script) write their text unescaped.</summary>
    private static void Serialize(Node node, StringBuilder sb)
    {
        if (node is TextNode text)
        {
            sb.Append(EscapeText(text.Data ?? ""));
            return;
        }
        if (node is Element el)
        {
            sb.Append('<').Append(el.TagName);
            foreach (var kv in el.Attributes)
            {
                sb.Append(' ').Append(kv.Key);
                if (kv.Value != null && kv.Value.Length > 0)
                    sb.Append("=\"").Append(EscapeAttr(kv.Value)).Append('"');
            }
            sb.Append('>');
            if (!HtmlTags.IsVoid(el.TagName))
            {
                bool raw = HtmlTags.IsRawText(el.TagName);
                List<Node> children = el.ChildList;
                for (int i = 0; i < children.Count; i++)
                {
                    if (raw && children[i] is TextNode rt) sb.Append(rt.Data);
                    else Serialize(children[i], sb);
                }
                sb.Append("</").Append(el.TagName).Append('>');
            }
        }
    }

    /// <summary>Escapes the characters that would change meaning in text content.</summary>
    internal static string EscapeText(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '&') sb.Append("&amp;");
            else if (c == '<') sb.Append("&lt;");
            else if (c == '>') sb.Append("&gt;");
            else sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>Escapes the characters that would break out of a double-quoted attribute value.</summary>
    private static string EscapeAttr(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '&') sb.Append("&amp;");
            else if (c == '"') sb.Append("&quot;");
            else sb.Append(c);
        }
        return sb.ToString();
    }
}