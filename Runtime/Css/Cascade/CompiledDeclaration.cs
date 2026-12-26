#nullable enable
namespace HtmlUi.Css;

/// <summary>A declaration with its property looked up and its value checked, ready for any number of elements.</summary>
internal sealed class CompiledDeclaration
{
    /// <summary>The property handler this declaration feeds.</summary>
    public required PropertyHandler Property { get; init; }

    /// <summary>Value text as written (trimmed by the reader); parsed again per element when <see cref="HasVariables"/>.</summary>
    public string Value { get; init; } = "";

    /// <summary>True for <c>!important</c> declarations.</summary>
    public bool Important { get; init; }

    /// <summary>The CSS-wide keyword (<c>inherit</c>/<c>initial</c>/<c>unset</c>) the value is, or None.</summary>
    public CssWideKeyword Keyword { get; init; }

    /// <summary>True when the value contains var() and can only be checked per element.</summary>
    public bool HasVariables { get; init; }

    /// <summary>For messages about the value of a single element.</summary>
    public required Declaration Source { get; init; }
}
