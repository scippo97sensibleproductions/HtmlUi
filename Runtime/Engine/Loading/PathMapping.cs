#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

namespace HtmlUi.Engine;

/// <summary>Turns paths in a page into files below the root folder. Links that the developer placed inside the folder are followed.</summary>
internal static class PathMapping
{
    /// <summary>Maps a page path to a full path; false when it is no path or leaves the root.</summary>
    public static bool TryMap(string root, string path, [NotNullWhen(true)] out string? fullPath)
    {
        fullPath = null;
        if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(path)) return false;
        try
        {
            // Percent signs are decoded first, so encoded separators cannot slip past the check.
            string decoded = Uri.UnescapeDataString(StripQueryAndFragment(path));
            if (decoded.Length == 0 || decoded.Any(char.IsControl) || IsDrivePath(decoded) || HasSchemeOrAds(decoded)) return false;
            string rootFull = Path.GetFullPath(root);
            string candidate = Path.GetFullPath(Path.Combine(rootFull, NormalizeSeparators(decoded.TrimStart('/', '\\'))));
            if (!IsInsideRoot(rootFull, candidate)) return false;
            fullPath = candidate;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException)
        {
            return false;
        }
    }

    /// <summary>True for any colon: URL schemes (https:, data:) and Windows alternate data streams at any depth.</summary>
    private static bool HasSchemeOrAds(string path) => path.Contains(':', StringComparison.Ordinal);

    /// <summary>The part of a reference that names the file.</summary>
    public static string StripQueryAndFragment(string path)
    {
        int cut = path.AsSpan().IndexOfAny('?', '#');
        return cut < 0 ? path : path[..cut];
    }

    /// <summary>Maps a full path back to a slash-separated page path, or null outside the root.</summary>
    public static string? ToPagePath(string root, string fullPath)
    {
        try
        {
            string rootFull = Path.GetFullPath(root), full = Path.GetFullPath(fullPath);
            if (full == rootFull) return "";
            return IsInsideRoot(rootFull, full) ? full[WithTrailingSeparator(rootFull).Length..].Replace(Path.DirectorySeparatorChar, '/') : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or IOException)
        {
            return null;
        }
    }

    /// <summary>Case-insensitive on Windows (matching the filesystem and the CLI helper), ordinal elsewhere.</summary>
    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static bool IsInsideRoot(string rootFull, string candidate)
        => candidate.Equals(rootFull, PathComparison) || candidate.StartsWith(WithTrailingSeparator(rootFull), PathComparison);

    private static string WithTrailingSeparator(string path) => Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;

    /// <summary>Both separators become the platform one.</summary>
    private static string NormalizeSeparators(string path) => path.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

    /// <summary>True for drive-relative/absolute and UNC paths, which must never enter the ui folder.</summary>
    private static bool IsDrivePath(string path)
        => path.Length >= 2 && path[1] == ':' && char.IsLetter(path[0]) || path.StartsWith(@"\\", StringComparison.Ordinal);
}
