#nullable enable

namespace HtmlUi.Css;

/// <summary>How words may break.</summary>
public enum WordBreak
{
    /// <summary>Normal break opportunities only (the default).</summary>
    Normal,

    /// <summary>Break anywhere, even mid-word (still keeps clusters together).</summary>
    BreakAll,

    /// <summary>Break after hyphens only; words stay whole.</summary>
    KeepAll,
}
