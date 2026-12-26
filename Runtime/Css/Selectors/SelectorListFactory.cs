#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Builds the public list view from compiled complex selectors.</summary>
internal static class SelectorListFactory
{
    /// <summary>Wraps compiled selectors with their public items.</summary>
    internal static SelectorList Build(List<ComplexSelector> items) => new()
    {
        Complex = [.. items],
        Items = items.ConvertAll(static c => new PseudoSelector(c) { Specificity = c.Specificity, PseudoElement = c.PseudoElement }),
    };
}
