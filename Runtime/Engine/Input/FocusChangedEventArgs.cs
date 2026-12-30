#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Raised when the focus moves, with the new element or null when nothing has it any more.</summary>
public sealed class FocusChangedEventArgs : System.EventArgs
{
    /// <summary>The element that now has the focus, or null.</summary>
    public Element? Element { get; }

    /// <summary>Builds the change with its element.</summary>
    public FocusChangedEventArgs(Element? element) => Element = element;
}
