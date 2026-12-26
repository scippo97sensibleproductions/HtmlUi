#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Registry entry describing one CSS property; drives diagnostics and the generated docs.</summary>
public sealed record PropertyDefinition
{
    /// <summary>Property name as written in CSS.</summary>
    public string Name { get; init; } = "";

    /// <summary>True when children inherit this property's value.</summary>
    public bool Inherited { get; init; }

    /// <summary>CSS initial value as text.</summary>
    public string Initial { get; init; } = "";

    /// <summary>True when the property can be transitioned/animated.</summary>
    public bool Animatable { get; init; }

    /// <summary>Dirty work a change of this property implies (paint-only for colours/transforms, layout for sizes).</summary>
    public DirtyFlags Affects { get; init; }

    /// <summary>Value syntax as shown in diagnostics and the reference.</summary>
    public string Syntax { get; init; } = "";

    /// <summary>One-sentence meaning, shown in the generated reference.</summary>
    public string Description { get; init; } = "";

    /// <summary>A complete declaration example that parses without a diagnostic.</summary>
    public string Example { get; init; } = "";
}
