#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>One token: tag name, attributes, or text/comment content.</summary>
internal sealed class HtmlToken
{
    internal HtmlTokenKind Kind;
    internal string Tag = "";
    internal string Text = "";
    internal List<KeyValuePair<string, string>> Attributes = [];
    internal bool SelfClosing;

    /// <summary>True when the page ends inside the token.</summary>
    internal bool IsCutOff;
    internal int Line;
    internal int Column;
}