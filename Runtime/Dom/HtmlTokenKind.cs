#nullable enable
namespace HtmlUi.Dom;

/// <summary>Lexical kind of one token; the tree builder decides what each kind means.</summary>
internal enum HtmlTokenKind { Text, StartTag, EndTag, Comment, Doctype }