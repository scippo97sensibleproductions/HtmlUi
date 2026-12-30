using System;
using System.Collections.Generic;
using System.Text;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>An in-memory resource loader so loader tests need no files on disk.</summary>
internal class MemoryLoader : IResourceLoader
{
    /// <summary>In-memory files keyed by exact path.</summary>
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);

    /// <summary>Stores text at a path, replacing anything there.</summary>
    public MemoryLoader Add(string path, string text)
    {
        files[Key(path)] = Encoding.UTF8.GetBytes(text ?? "");
        return this;
    }

    /// <summary>Stores bytes at a path, replacing anything there.</summary>
    public MemoryLoader Add(string path, byte[] bytes)
    {
        files[Key(path)] = (byte[])(bytes ?? []).Clone();
        return this;
    }

    /// <inheritdoc />
    public virtual bool TryReadText(string path, out string text)
    {
        if (path != null && files.TryGetValue(Key(path), out byte[] bytes))
        {
            text = Encoding.UTF8.GetString(bytes);
            return true;
        }
        text = null;
        return false;
    }

    /// <inheritdoc />
    public bool TryReadBytes(string path, out byte[] bytes)
    {
        if (path != null && files.TryGetValue(Key(path), out byte[] stored))
        {
            bytes = (byte[])stored.Clone();
            return true;
        }
        bytes = null;
        return false;
    }

    /// <inheritdoc />
    public virtual string Resolve(string basePath, string relative)
    {
        string reference = (relative ?? "").Trim();
        if (reference.Length == 0) return Normalize(basePath ?? "");
        if (reference[0] == '/') return Normalize(reference[1..]);
        string baseText = basePath ?? "";
        int slash = baseText.LastIndexOf('/');
        string folder = slash >= 0 ? baseText[..slash] : "";
        string joined = folder.Length == 0 ? reference : folder + "/" + reference;
        return Normalize(joined).TrimStart('/');
    }

    private static string Key(string path) => Normalize((path ?? "").Trim().TrimStart('/'));

    /// <summary>Folds dot segments; a leading slash marks the root and is kept for display by callers only.</summary>
    internal static string Normalize(string path)
    {
        if (path.Length == 0) return "";
        bool absolute = path[0] == '/';
        string[] parts = path.Split('/');
        var kept = new List<string>(parts.Length);
        foreach (string part in parts)
        {
            if (part.Length == 0 || part == ".") continue;
            if (part == "..")
            {
                if (kept.Count > 0) kept.RemoveAt(kept.Count - 1);
                continue;
            }
            kept.Add(part);
        }
        string joined = string.Join("/", kept);
        return absolute ? "/" + joined : joined;
    }
}
