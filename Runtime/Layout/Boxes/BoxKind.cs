#nullable enable
namespace HtmlUi.Layout;

/// <summary>Origin of a layout box; Before/After/Anonymous boxes have no direct element of their own.</summary>
public enum BoxKind { Element, Before, After, Anonymous, Text }
