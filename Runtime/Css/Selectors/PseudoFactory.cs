#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Builds the simple selector for one pseudo-class name.</summary>
internal delegate SimpleSelector PseudoFactory(CssScanner scanner, int depth, DiagnosticBag? bag, string source);
