#nullable enable

namespace HtmlUi.Css;

/// <summary>Which line a border draws: nothing, one line, dashes, dots, or two thin lines.</summary>
public enum BorderStyle
{
    /// <summary>No border, or hidden.</summary>
    None,

    /// <summary>One solid line.</summary>
    Solid,

    /// <summary>Short solid dashes separated by gaps.</summary>
    Dashed,

    /// <summary>Round dots separated by gaps.</summary>
    Dotted,

    /// <summary>Two thin lines with a gap between them.</summary>
    DoubleLine,
}
