#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>One parsed style rule; Order breaks cascade ties after specificity.</summary>
public sealed record StyleRule
{
    /// <summary>Selector list; any one item matching applies the declarations.</summary>
    public required SelectorList Selectors { get; init; }

    /// <summary>Declarations as written, in order.</summary>
    public IReadOnlyList<Declaration> Declarations { get; init; } = [];

    /// <summary>Condition from an enclosing @media, or null when unconditional.</summary>
    public MediaCondition? Media { get; init; }

    /// <summary>Running index across the sheet, breaking cascade ties after specificity.</summary>
    public int Order { get; init; }
}
