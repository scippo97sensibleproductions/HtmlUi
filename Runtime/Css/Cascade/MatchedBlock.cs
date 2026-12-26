#nullable enable
namespace HtmlUi.Css;

/// <summary>A block that applies to an element, with what decides between competing blocks.</summary>
internal readonly record struct MatchedBlock(DeclarationBlock Block, bool IsUserAgent, int Specificity, int Order);
