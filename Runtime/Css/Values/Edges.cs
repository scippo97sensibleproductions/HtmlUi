#nullable enable
namespace HtmlUi.Css;

/// <summary>Four-sided box values in CSS order, shared by margin, padding, border and inset.</summary>
public readonly record struct Edges<T>(T Top, T Right, T Bottom, T Left)
{
    /// <summary>The same value everywhere.</summary>
    public Edges(T value) : this(value, value, value, value) { }
}
