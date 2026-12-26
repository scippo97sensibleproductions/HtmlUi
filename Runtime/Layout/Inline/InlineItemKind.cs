#nullable enable
namespace HtmlUi.Layout;

/// <summary>What one entry of the flattened inline content stands for.</summary>
internal enum InlineItemKind
{
    /// <summary>Characters of a Text box.</summary>
    Text,
    /// <summary>Start edge of an inline box.</summary>
    Open,
    /// <summary>End edge of an inline box.</summary>
    Close,
    /// <summary>A box placed like one big character: inline-block, inline-flex, image.</summary>
    Atomic,
    /// <summary>A forced line break: br or a kept newline.</summary>
    Break,
    /// <summary>An absolutely positioned box; takes no room, but its static position is here.</summary>
    OutOfFlow,
}
