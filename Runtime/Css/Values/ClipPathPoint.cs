#nullable enable
namespace HtmlUi.Css;

/// <summary>One vertex of a <c>clip-path: polygon(...)</c> shape, lengths kept unresolved.</summary>
public readonly record struct ClipPathPoint(Length X, Length Y);
