#nullable enable
namespace HtmlUi.Css;

/// <summary>One raw property/value pair with its source location for diagnostics.</summary>
public sealed record Declaration
{
    /// <summary>Property name; lower-cased except for custom properties (--x keep their case).</summary>
    public string Property { get; init; } = "";

    /// <summary>Value text with comments stripped and any trailing <c>!important</c> removed into <see cref="Important"/>.</summary>
    public string Value { get; init; } = "";

    /// <summary>True when the declaration ended with <c>!important</c>.</summary>
    public bool Important { get; init; }

    /// <summary>Name of the file this declaration came from.</summary>
    public string Source { get; init; } = "";

    /// <summary>1-based line of the property name.</summary>
    public int Line { get; init; }

    /// <summary>1-based column of the property name.</summary>
    public int Column { get; init; }
}
