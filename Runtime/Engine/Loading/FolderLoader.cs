#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;

namespace HtmlUi.Engine;

/// <summary>Reads the files of pages from one folder and refuses every path that leaves it.</summary>
public sealed class FolderLoader(string root, Action<string>? warn = null) : IResourceLoader
{
    /// <summary>Larger than any sensible font or image; a wrong file must not fill the memory.</summary>
    private const long MaxBytes = 256L * 1024 * 1024;

    /// <summary>The folder with the pages.</summary>
    public string Root { get; } = Path.GetFullPath(root);

    public bool TryReadText(string path, [NotNullWhen(true)] out string? text)
        => (text = Read(path, static file => File.ReadAllText(file, Encoding.UTF8))) != null;

    public bool TryReadBytes(string path, [NotNullWhen(true)] out byte[]? bytes)
        => (bytes = Read(path, File.ReadAllBytes)) != null;

    /// <summary>Resolves a reference against its referring page, or null when it leaves the folder.</summary>
    public string? Resolve(string basePath, string relative)
    {
        string reference = PathMapping.StripQueryAndFragment(relative ?? "");
        string safeBase = basePath ?? "";
        if (reference.Length == 0) return safeBase.Length == 0 ? null : safeBase;
        string folder = reference[0] is '/' or '\\' ? "" : safeBase[..(safeBase.LastIndexOf('/') + 1)];
        return PathMapping.TryMap(Root, folder + reference, out string? full) ? PathMapping.ToPagePath(Root, full) : null;
    }

    private T? Read<T>(string path, Func<string, T> read) where T : class
    {
        if (!PathMapping.TryMap(Root, path, out string? full)) return null;
        try
        {
            var file = new FileInfo(full);
            if (!file.Exists) return null;
            if (file.Length <= MaxBytes) return read(full);
            // A warn callback may throw any exception type; contain it (control-flow exceptions excluded).
            try { warn?.Invoke($"'{path}' is larger than {MaxBytes / 1024 / 1024} MB and is not read"); } catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A throwing warn callback must not escape a read that otherwise succeeded in reporting failure.
            try { warn?.Invoke($"'{path}' cannot be read: {ex.Message}"); } catch (Exception warnEx) when (warnEx is not OutOfMemoryException and not StackOverflowException) { }
        }
        return null;
    }
}
