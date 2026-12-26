#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>The supported pseudo-class names, for tools and documentation.</summary>
public static class SelectorNames
{
    /// <summary>All supported pseudo-class names, sorted.</summary>
    public static IReadOnlyList<string> Names { get; } =
        PseudoClasses.All.Select(p => p.Name).OrderBy(static n => n, StringComparer.Ordinal).ToArray();
}
