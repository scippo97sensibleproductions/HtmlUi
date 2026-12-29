#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace HtmlUi.Engine;

/// <summary>
/// Reads pages that are already in memory — a downloaded bundle, a packed archive, or pages for a platform
/// where StreamingAssets are not files (Android, the web). Paths follow the same rules as <see cref="FolderLoader"/>:
/// references resolve inside one logical folder, and anything leaving it is refused.
/// <see cref="Add(string, byte[])"/> may be called from a download thread while the game reads on the main thread.
/// </summary>
public sealed class MemoryResourceLoader : IResourceLoader
{
    /// <summary>Maps logical paths only; it never reads the disk. Reusing it keeps the path rules identical to files.</summary>
    private static readonly FolderLoader Paths = new("ui");

    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly object gate = new();

    /// <summary>Creates an empty loader; fill it with <see cref="Add(string, string)"/>.</summary>
    public MemoryResourceLoader()
    {
    }

    /// <summary>Creates a loader holding copies of the given files, keyed by their page paths.</summary>
    public MemoryResourceLoader(IReadOnlyDictionary<string, byte[]> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        foreach (KeyValuePair<string, byte[]> file in files) Add(file.Key, file.Value);
    }

    /// <summary>Stores text at a path, replacing anything there. Returns this loader for chaining.</summary>
    public MemoryResourceLoader Add(string path, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Add(path, Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Stores bytes at a path, replacing anything there. Returns this loader for chaining.</summary>
    public MemoryResourceLoader Add(string path, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        string? key = Key(path);
        if (string.IsNullOrEmpty(key)) throw new ArgumentException($"path '{path}' leaves the ui folder", nameof(path));
        lock (gate) files[key] = (byte[])bytes.Clone();
        return this;
    }

    /// <inheritdoc />
    public bool TryReadText(string path, [NotNullWhen(true)] out string? text)
    {
        text = null;
        if (!TryGet(path, out byte[]? bytes) || bytes == null) return false;
        // Like reading a UTF-8 file, a byte order mark is not part of the text.
        int offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        text = Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
        return true;
    }

    /// <inheritdoc />
    public bool TryReadBytes(string path, [NotNullWhen(true)] out byte[]? bytes)
    {
        if (!TryGet(path, out byte[]? stored) || stored == null) { bytes = null; return false; }
        bytes = (byte[])stored.Clone();
        return true;
    }

    /// <inheritdoc />
    public string? Resolve(string basePath, string relative) => Paths.Resolve(basePath, relative);

    /// <summary>The stored bytes for a path, normalized the folder way; the array itself is never mutated.</summary>
    private bool TryGet(string path, out byte[]? bytes)
    {
        bytes = null;
        string? key = string.IsNullOrEmpty(path) ? null : Key(path);
        if (key == null) return false;
        lock (gate) return files.TryGetValue(key, out bytes);
    }

    /// <summary>The dictionary key for a path: root-relative, dot segments folded, escapes refused (null).</summary>
    private static string? Key(string path) => Paths.Resolve(string.Empty, "/" + path);
}
