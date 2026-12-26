#nullable enable
namespace HtmlUi.Css;

/// <summary>Which sizing keyword a <see cref="Length"/> carries; only <see cref="Value"/> carries a number.</summary>
public enum LengthKind
{
    /// <summary>The <c>auto</c> keyword.</summary>
    Auto,

    /// <summary>The <c>none</c> keyword.</summary>
    None,

    /// <summary>A px + percent value, possibly from <c>calc()</c>.</summary>
    Value,

    /// <summary><c>min-content</c>: the smallest size that still fits the content.</summary>
    MinContent,

    /// <summary><c>max-content</c>: the size the content wants with no wrapping.</summary>
    MaxContent,

    /// <summary><c>fit-content</c>: clamped to the available space.</summary>
    FitContent,
}
