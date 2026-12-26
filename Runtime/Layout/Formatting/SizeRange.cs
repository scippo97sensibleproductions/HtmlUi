#nullable enable
namespace HtmlUi.Layout;

/// <summary>Min-content and max-content width of a box or of its content.</summary>
internal readonly record struct SizeRange(float Min, float Max);
