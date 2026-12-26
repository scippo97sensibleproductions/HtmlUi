#nullable enable
namespace HtmlUi.Css;

/// <summary>The compiled declarations between one pair of braces or of one style attribute.</summary>
internal sealed record DeclarationBlock(CompiledDeclaration[] Properties, CustomProperty[] Variables);
