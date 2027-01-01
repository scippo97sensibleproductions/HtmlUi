#nullable enable

namespace HtmlUi.Css;

/// <summary>Whether an unbreakable word may be broken when nothing else fits.</summary>
public enum OverflowWrap
{
    /// <summary>Words overflow rather than break (the default).</summary>
    Normal,

    /// <summary>Words break if they do not fit even on a line of their own.</summary>
    BreakWord,

    /// <summary>As <see cref="BreakWord"/> (the older name).</summary>
    Anywhere,
}
