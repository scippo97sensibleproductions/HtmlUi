#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Text;

namespace HtmlUi.Engine;

/// <summary>Loads the fonts that stylesheets declare so every page can show text.</summary>
internal sealed class FontLoader(IResourceLoader loader, ILocalFonts localFonts, DiagnosticBag diagnostics)
{
    // One parsed face is cached per Load call: several rules often share one file, and parsing twice wastes memory.
    private readonly Dictionary<string, FontFace> parsedByKey = new(StringComparer.OrdinalIgnoreCase);

    // The common generic family a page expects; registered from system fonts when no rule provides it.
    private const string SansSerifFamily = "sans-serif";

    // Set when a rule itself registered sans-serif, so the fallback pass stays quiet for such pages.
    private bool sansSerifFromRule;

    // Why the last file could not be used; null when it was not found at all.
    private string? parseError;

    // Order matters: the first available native face becomes the page fallback, so prefer the platform default.
    private static readonly string[] FallbackFamilies =
    [
        "Segoe UI", "Arial", "Helvetica", "DejaVu Sans", "Liberation Sans", "Roboto",
    ];

    /// <summary>A library with at least one font, unless not even a fallback can be found.</summary>
    public FontLibrary Load(IEnumerable<Stylesheet> stylesheets)
    {
        parsedByKey.Clear();
        sansSerifFromRule = false;
        var library = new FontLibrary();
        if (stylesheets is null)
        {
            RegisterSansSerifFallback(library);
            return library;
        }

        foreach (Stylesheet stylesheet in stylesheets)
        {
            if (stylesheet is null || stylesheet.FontFaces is null)
                continue;
            foreach (FontFaceRule rule in stylesheet.FontFaces)
                LoadRule(library, rule);
        }

        RegisterSansSerifFallback(library);
        return library;
    }

    /// <summary>Registers the first source that loads; warns once with all tried sources when none do.</summary>
    private void LoadRule(FontLibrary library, FontFaceRule rule)
    {
        if (rule is null)
            return;
        List<string> attempted = [];
        var sources = rule.Sources ?? [];
        for (int i = 0; i < sources.Count; i++)
        {
            FontSource source = sources[i];
            if (source is null)
                continue;
            FontFace? face = null;
            parseError = null;
            if (!string.IsNullOrEmpty(source.Path))
            {
                attempted.Add(source.Path);
                face = LoadUrl(source.Path);
            }
            else if (!string.IsNullOrEmpty(source.Local))
            {
                attempted.Add("local(" + source.Local + ")");
                face = LoadLocal(source.Local);
            }
            if (face is not null)
            {
                library.Register(rule.Family, rule.Weight, rule.Italic, face);
                if (IsSansSerif(rule.Family))
                    sansSerifFromRule = true;
                return;
            }
            if (parseError is not null) attempted[^1] += " (" + parseError + ")";
        }

        WarnMissing(rule, attempted);
    }

    // One parsed face per file per Load, so shared files are read and parsed a single time.
    // A provider that throws or lies (true with null bytes) is a missing face, never a crash:
    // the attempted source is listed in LOAD002 either way.
    private FontFace? LoadUrl(string url)
    {
        if (parsedByKey.TryGetValue(url, out FontFace? cached))
            return cached;
        byte[]? bytes = null;
        try { if (loader.TryReadBytes(url, out byte[]? read)) bytes = read; }
        // A loader may throw any exception type; contain it as a missing face (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { bytes = null; }
        if (bytes == null) return null;
        return ParseOnce(url, bytes);
    }

    /// <summary>Loads a local(...) face by name, parsed once per Load like URL faces.</summary>
    private FontFace? LoadLocal(string name)
    {
        // Local faces have no path; the name is the cache key so one file is still parsed once per Load.
        string key = "local:" + name;
        if (parsedByKey.TryGetValue(key, out FontFace? cached))
            return cached;
        byte[]? bytes = null;
        try { if (localFonts.TryRead(name, out byte[]? read)) bytes = read; }
        // A fonts provider may throw any exception type; contain it as a missing face (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { bytes = null; }
        if (bytes == null) return null;
        return ParseOnce(key, bytes);
    }

    /// <summary>Parses and caches a face; format errors are remembered for the warning text.</summary>
    private FontFace? ParseOnce(string key, byte[] bytes)
    {
        try
        {
            return parsedByKey[key] = FontFace.Load(bytes, key);
        }
        catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException or OverflowException or ArgumentException)
        {
            // A damaged font file must degrade to LOAD002, never escape Load as an unnamed crash.
            parseError = ex.Message;
            return null;
        }
    }

    /// <summary>LOAD002 listing every source that was tried (with parse errors).</summary>
    private void WarnMissing(FontFaceRule rule, List<string> attempted)
    {
        string family = rule.Family ?? string.Empty;
        string list = string.Join(", ", attempted);
        diagnostics.Warn(
            "LOAD002",
            "font '" + family + "' could not be loaded: " + list,
            "check the src of @font-face; only .ttf files work",
            rule.BasePath ?? string.Empty,
            0,
            0);
    }

    /// <summary>When no rule provided sans-serif, register the first available system face (plus variants).</summary>
    private void RegisterSansSerifFallback(FontLibrary library)
    {
        if (sansSerifFromRule)
            return;
        FontFace? primary = null;
        string primaryFamily = "";
        for (int i = 0; i < FallbackFamilies.Length; i++)
        {
            FontFace? face = LoadLocal(FallbackFamilies[i]);
            if (face is not null)
            {
                primary = face;
                primaryFamily = FallbackFamilies[i];
                break;
            }
        }

        if (primary is null)
        {
            // Match only returns null for an empty library, so a missing stack means nothing is registered anywhere.
            if (library.Match([SansSerifFamily], 400, false) is null)
            {
                diagnostics.Error(
                    "LOAD002",
                    "no font found",
                    "add an @font-face rule",
                    string.Empty,
                    0,
                    0);
            }
            return;
        }

        library.Register(SansSerifFamily, 400, false, primary);
        RegisterVariant(library, primaryFamily, 700, false, primaryFamily + " Bold");
        RegisterVariant(library, primaryFamily, 400, true, primaryFamily + " Italic");
        RegisterVariant(library, primaryFamily, 700, true, primaryFamily + " Bold Italic");
    }

    /// <summary>Registers one system bold/italic variant under sans-serif when it exists.</summary>
    private void RegisterVariant(FontLibrary library, string family, int weight, bool italic, string localName)
    {
        FontFace? face = LoadLocal(localName);
        if (face is not null)
            library.Register(SansSerifFamily, weight, italic, face);
    }

    /// <summary>True when a family name means the generic sans-serif.</summary>
    private static bool IsSansSerif(string family) =>
        string.Equals(family?.Trim().Trim('\'', '"').Trim(), SansSerifFamily, StringComparison.OrdinalIgnoreCase);
}
