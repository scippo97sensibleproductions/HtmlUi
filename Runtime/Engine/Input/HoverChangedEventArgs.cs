#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Raised when the pointer comes over another control that can be used, with null when it is over none.</summary>
public sealed class HoverChangedEventArgs : System.EventArgs
{
    /// <summary>The control now under the pointer, or null.</summary>
    public Element? Element { get; }

    /// <summary>Builds the change with its element.</summary>
    public HoverChangedEventArgs(Element? element) => Element = element;
}
