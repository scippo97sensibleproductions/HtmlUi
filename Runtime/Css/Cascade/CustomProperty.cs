#nullable enable
namespace HtmlUi.Css;

/// <summary>A declaration of a --name variable.</summary>
internal readonly record struct CustomProperty(string Name, string Value, bool Important);
