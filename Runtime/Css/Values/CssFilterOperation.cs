#nullable enable

namespace HtmlUi.Css;

/// <summary>One filter function of a <c>filter</c> list, with its amount already clamped to its range.</summary>
public readonly record struct CssFilterOperation(FilterKind Kind, float Amount);
