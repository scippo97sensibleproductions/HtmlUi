#nullable enable
namespace HtmlUi.Css;

/// <summary>How far a failed right-to-left match reaches, so outer loops stop when no other candidate can succeed.</summary>
internal enum MatchOutcome { Matched, FailsHere, FailsForAllSiblings, FailsForAllAncestors }
