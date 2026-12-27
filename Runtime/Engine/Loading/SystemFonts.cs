#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Collections.Frozen;
using System.IO;
using System.Linq;
using System.Text;

namespace HtmlUi.Engine;

/// <summary>The fonts in the font folder of the operating system, by well-known names.</summary>
public sealed class SystemFonts : ILocalFonts
{
    // Well-known names avoid scanning folders for the everyday families a page asks for by name.
    private static readonly FrozenDictionary<string, string> KnownFiles = CreateKnownFiles();

    // Extra places POSIX font stacks keep system faces; Windows needs only SpecialFolder.Fonts.
    private static readonly string[] ExtraFolders =
    [
        "/usr/share/fonts",
        "/System/Library/Fonts",
        "/Library/Fonts",
    ];

    /// <summary>Font files larger than this are refused (64 MB).</summary>
    private const long MaxFontBytes = 64L * 1024 * 1024;

    /// <summary>The object that all pages share.</summary>
    public static SystemFonts Shared { get; } = new();

    /// <summary>All fonts by name. Listing them takes long, so it only happens when a file is not directly in a font folder.</summary>
    private readonly Lazy<Dictionary<string, string>> byNormalizedName = new(static () => IndexFolders());

    /// <summary>Reads the font file for a name as written in local(...), without throwing on bad folders.</summary>
    public bool TryRead(string name, [NotNullWhen(true)] out byte[]? bytes)
    {
        bytes = null;
        if (string.IsNullOrWhiteSpace(name))
            return false;
        string? path = Resolve(name);
        if (path is null)
            return false;
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length <= 0 || info.Length > MaxFontBytes) return false;
            bytes = File.ReadAllBytes(path);
            return true;
        }
        catch (Exception ex) when (IsUnreadable(ex))
        {
            return false;
        }
    }

    /// <summary>Known-file shortcut, then "&lt;name&gt;.ttf", then "&lt;name&gt;-Regular.ttf" in the font folders.</summary>
    private string? Resolve(string name)
    {
        string normalized = Normalize(name);
        if (KnownFiles.TryGetValue(normalized, out string? known))
            return FindFile(known);

        string fileName = name.Trim();
        string? direct = FindFile(fileName + ".ttf");
        if (direct is not null)
            return direct;
        return FindFile(fileName + "-Regular.ttf");
    }

    /// <summary>Direct hit in a font folder, else the lazy normalized-name index.</summary>
    private string? FindFile(string fileName)
        => FindInFolders(fileName) ?? byNormalizedName.Value.GetValueOrDefault(Normalize(Path.GetFileNameWithoutExtension(fileName)));

    /// <summary>Builds the normalized-name index over all font folders (first file wins).</summary>
    private static Dictionary<string, string> IndexFolders()
    {
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in FontFolders()) IndexFolder(folder, index);
        return index;
    }

    /// <summary>Adds every .ttf under one folder to the index; unreadable folders are skipped silently.</summary>
    private static void IndexFolder(string folder, Dictionary<string, string> index)
    {
        if (string.IsNullOrEmpty(folder))
            return;
        try
        {
            if (!Directory.Exists(folder))
                return;
            foreach (string file in Directory.EnumerateFiles(folder, "*.ttf", SearchOption.AllDirectories))
            {
                string fileName = Path.GetFileName(file);
                if (string.IsNullOrEmpty(fileName))
                    continue;
                string key = Normalize(Path.GetFileNameWithoutExtension(fileName));
                index.TryAdd(key, file);
            }
        }
        catch (Exception ex) when (IsUnreadable(ex))
        {
            // A missing or unreadable font folder must not fail a page; the caller reports the missing font.
        }
    }

    /// <summary>First existing file with this name across the font folders.</summary>
    private static string? FindInFolders(string fileName)
    {
        foreach (string folder in FontFolders())
        {
            string candidate = Path.Combine(folder, fileName);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    /// <summary>Platform font folder first, then the well-known POSIX/macOS ones.</summary>
    private static IEnumerable<string> FontFolders()
        => [.. ExtraFolders.Prepend(Environment.GetFolderPath(Environment.SpecialFolder.Fonts)).Where(static folder => folder.Length > 0)];

    private static bool IsUnreadable(Exception exception) => exception is IOException or UnauthorizedAccessException;

    // Names compare without case, spaces and hyphens, because CSS local() spellings vary by platform.
    private static string Normalize(string name)
    {
        if (string.IsNullOrEmpty(name))
            return string.Empty;
        var builder = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            if (c == ' ' || c == '-' || c == '\t')
                continue;
            builder.Append(char.ToLowerInvariant(c));
        }
        return builder.ToString();
    }

    /// <summary>Well-known family→file shortcuts (Segoe UI family on Windows, Arial elsewhere).</summary>
    private static FrozenDictionary<string, string> CreateKnownFiles()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Normalize("Segoe UI")] = "segoeui.ttf",
            [Normalize("Segoe UI Bold")] = "segoeuib.ttf",
            [Normalize("Segoe UI Italic")] = "segoeuii.ttf",
            [Normalize("Segoe UI Bold Italic")] = "segoeuiz.ttf",
            [Normalize("Segoe UI Symbol")] = "seguisym.ttf",
            [Normalize("Arial")] = "arial.ttf",
            [Normalize("Arial Bold")] = "arialbd.ttf",
            [Normalize("Arial Italic")] = "ariali.ttf",
            [Normalize("Arial Bold Italic")] = "arialbi.ttf",
        };
        return map.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}
