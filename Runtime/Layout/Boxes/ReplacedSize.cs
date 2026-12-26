#nullable enable
namespace HtmlUi.Layout;

/// <summary>Natural content size of a replaced element; HasRatio is false when only the 300x150 fallback is known.</summary>
internal readonly record struct ReplacedSize(float Width, float Height, bool HasRatio);
