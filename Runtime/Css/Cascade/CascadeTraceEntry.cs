#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>The matched rules and winning declarations of one box at one restyle.</summary>
public sealed class CascadeTraceEntry
{
    /// <summary>The element the box belongs to.</summary>
    public required Element Element { get; init; }

    /// <summary>Pseudo-element name ("", "before", "after", "picker", "picker-icon").</summary>
    public required string Pseudo { get; init; }

    /// <summary>One line per matched block: specificity, source order, origin.</summary>
    public required IReadOnlyList<string> Matched { get; init; }

    /// <summary>One line per winning declaration: property, value, importance, source.</summary>
    public required IReadOnlyList<string> Winners { get; init; }

    /// <summary>Custom properties in scope, as "--name: value".</summary>
    public required IReadOnlyList<string> Variables { get; init; }
}
