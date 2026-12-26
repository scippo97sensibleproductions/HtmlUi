#nullable enable
using System.Diagnostics.CodeAnalysis;
namespace HtmlUi.Engine;

/// <summary>File access behind an interface so pages load from StreamingAssets, disk or tests identically.</summary>
public interface IResourceLoader
{
    /// <summary>Reads a text resource by path.</summary>
    bool TryReadText(string path, [NotNullWhen(true)] out string? text);

    /// <summary>Reads a binary resource (fonts, images) by path.</summary>
    bool TryReadBytes(string path, [NotNullWhen(true)] out byte[]? bytes);

    /// <summary>Joins a relative reference onto a base path; null when it leaves the folder of the pages.</summary>
    string? Resolve(string basePath, string relative);
}
