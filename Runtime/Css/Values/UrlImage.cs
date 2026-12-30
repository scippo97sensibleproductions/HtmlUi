#nullable enable
namespace HtmlUi.Css;

/// <summary>An image referenced by a page-relative address, resolved through the resource loader at paint time.</summary>
public sealed record UrlImage(string Address) : CssImage;
