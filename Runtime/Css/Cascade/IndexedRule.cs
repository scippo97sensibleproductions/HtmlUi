#nullable enable
namespace HtmlUi.Css;

/// <summary>One selector of a rule and what applies when it matches.</summary>
internal readonly record struct IndexedRule(ComplexSelector Selector, MatchedBlock Match);
