#nullable enable
namespace HtmlUi.Css;

/// <summary>One @font-face source: either a URL or a local family name.</summary>
public sealed record FontSource
{
    /// <summary>File address for <c>url(...)</c> sources; null for <c>local(...)</c>.</summary>
    public string? Url { get; init; }

    /// <summary>Installed family name for <c>local(...)</c> sources; null for <c>url(...)</c>.</summary>
    public string? Local { get; init; }
}
