#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Items that share one line, with the line's place across the container.</summary>
internal sealed class FlexLine(List<FlexItem> items)
{
    /// <summary>Items of this line, in main order.</summary>
    public List<FlexItem> Items => items;

    /// <summary>Line cross size.</summary>
    public float Cross { get; set; }

    /// <summary>Line cross position from the content-box cross start.</summary>
    public float CrossPosition { get; set; }
}
