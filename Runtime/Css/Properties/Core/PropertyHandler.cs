#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Everything the engine knows about one CSS property, longhand or shorthand.</summary>
internal abstract class PropertyHandler(string name)
{
    /// <summary>Property name as written in CSS.</summary>
    public string Name { get; } = name;

    /// <summary>What has to be redone when the value changes (paint-only for colour/transform, layout for sizes).</summary>
    public DirtyFlags Affects { get; init; }

    /// <summary>True when children inherit this property.</summary>
    public bool Inherited { get; init; }

    /// <summary>CSS initial value as text, for docs and hints.</summary>
    public string Initial { get; init; } = "";

    /// <summary>True when there are values between two values.</summary>
    public abstract bool IsAnimatable { get; }

    /// <summary>For font-size and color: em and currentColor in the value mean those of the parent.</summary>
    public bool IsRelativeToParent { get; init; }

    /// <summary>Tells what the engine leaves out of a valid value, or null when it does all of it.</summary>
    public Func<ComputedStyle, string?>? LimitOf { get; init; }

    /// <summary>Allowed values in the notation of CSS specifications.</summary>
    public string Syntax { get; init; } = "";

    /// <summary>One-sentence meaning, shown in diagnostics and the reference.</summary>
    public string Description { get; init; } = "";

    /// <summary>A complete valid declaration, for the guide and for hints.</summary>
    public string Example { get; init; } = "";

    /// <summary>What tools and the documentation see of the property.</summary>
    public PropertyDefinition Describe() => new()
    {
        Name = Name, Inherited = Inherited, Initial = Initial, Animatable = IsAnimatable, Affects = Affects,
        Syntax = Syntax, Description = Description, Example = Example,
    };

    /// <summary>
    /// Parses the value into the target. On false the target of a shorthand may be half written, so it only ever gets a
    /// style that is thrown away; a longhand writes all or nothing.
    /// </summary>
    public abstract bool TryApply(ComputedStyle target, string value, in ValueContext context);
}
