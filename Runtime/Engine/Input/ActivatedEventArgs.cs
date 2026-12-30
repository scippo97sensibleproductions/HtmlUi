#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Raised when a control was clicked or submitted and no listener prevented it.</summary>
public sealed class ActivatedEventArgs : System.EventArgs
{
    /// <summary>The control that was activated.</summary>
    public Element Element { get; }

    /// <summary>Builds the activation with its element.</summary>
    public ActivatedEventArgs(Element element) => Element = element;
}
