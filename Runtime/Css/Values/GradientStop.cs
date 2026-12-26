#nullable enable
namespace HtmlUi.Css;

/// <summary>One gradient colour stop; null position means it is spaced evenly by the baker.</summary>
public readonly record struct GradientStop(Color4 Color, Length? Position);
