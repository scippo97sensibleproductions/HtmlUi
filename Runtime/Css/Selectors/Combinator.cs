#nullable enable
namespace HtmlUi.Css;

/// <summary>How a compound selector relates to the compound on its left.</summary>
internal enum Combinator { Descendant = 0, Child = 1, Adjacent = 2, Sibling = 3 }
