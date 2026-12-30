#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HtmlUi.Engine;

namespace HtmlUi.Cli;

/// <summary>Collects the texts of all pages into a translation file and keeps the translations that are already there.</summary>
internal static partial class TextsCommand
{
    /// <summary>Writes the file; texts nobody uses any more go to the end as comments, so no work is lost.</summary>
    public static int Run(CommandLine line)
    {
        string cwd = Directory.GetCurrentDirectory();
        string root = Path.GetFullPath(line.Page, cwd), output = Path.GetFullPath(line.OutputPath, cwd);
        if (!Directory.Exists(root))
        {
            Console.Error.WriteLine($"{line.Page} is not a folder");
            return 1;
        }

        var sections = new List<(string Name, IReadOnlyList<string> Texts)>();
        var loader = new FolderLoader(root);
        foreach (string file in FilesBelow(root, "*.html"))
        {
            string page = Path.GetRelativePath(root, file).Replace('\\', '/');
            sections.Add((page, PageTexts.Collect(UiPage.Load(page, loader, new FolderImages(loader)).Document)));
        }
        if (line.Code.Length > 0)
        {
            string code = Path.GetFullPath(line.Code, cwd);
            sections.AddRange(FilesBelow(code, "*.cs").Select(file => (Path.GetRelativePath(code, file).Replace('\\', '/'), TextsInCode(File.ReadAllText(file)))));
        }

        string old = File.Exists(output) ? File.ReadAllText(output) : "";
        string text = Merge(old, Path.GetFileNameWithoutExtension(output), sections, out int total, out int open);
        Directory.CreateDirectory(Path.GetDirectoryName(output) ?? cwd);
        File.WriteAllText(output, text, new UTF8Encoding(false));
        Console.WriteLine($"{line.OutputPath} {total} texts, {open} without a translation");
        return 0;
    }

    /// <summary>Texts given to a method called T, such as T("PLAY"), or marked in a table with N("PLAY").</summary>
    internal static IReadOnlyList<string> TextsInCode(string code)
        => CodeText().Matches(code).Select(match => TranslationTable.KeyOf(Unescape(match.Groups[1].Value))).Where(text => text.Any(char.IsLetter)).Distinct().ToList();

    /// <summary>Unescapes a captured C# string literal; malformed escapes keep the raw text instead of crashing.</summary>
    private static string Unescape(string value)
    {
        try { return Regex.Unescape(value); }
        catch (ArgumentException) { return value; }
    }

    /// <summary>Builds the file: its first comment is the name of the language, then one group per page.</summary>
    internal static string Merge(string old, string name, IEnumerable<(string Name, IReadOnlyList<string> Texts)> sections, out int total, out int open)
    {
        TranslationTable table = TranslationTable.Parse(old);
        IReadOnlyDictionary<string, string> known = table.Texts;
        var used = new HashSet<string>(StringComparer.Ordinal);
        string first = old.Split('\n')[0].Trim().TrimStart('\uFEFF');
        var sb = new StringBuilder(first.StartsWith('#') ? first : "# " + name).Append('\n');
        open = 0;
        foreach (var section in sections)
        {
            var fresh = section.Texts.Where(used.Add).ToList();
            if (fresh.Count == 0) continue;
            sb.Append("\n# ").Append(section.Name).Append('\n');
            foreach (string text in fresh)
            {
                // A line without " = " has no translation yet: the page shows the text as it is.
                bool done = known.TryGetValue(text, out string? translated) && translated.Length > 0;
                if (!done) open++;
                sb.Append(text).Append(done ? " = " + translated : " =").Append('\n');
            }
        }
        total = used.Count;
        var unused = known.Where(pair => !used.Contains(pair.Key)).ToList();
        if (unused.Count > 0) sb.Append("\n# Not used any more\n");
        foreach (var pair in unused) sb.Append("# ").Append(pair.Key).Append(" = ").Append(pair.Value).Append('\n');
        if (table.BadLines.Count > 0) sb.Append("\n# These lines have no \" = \" between text and translation\n");
        foreach (string bad in table.BadLines) sb.Append("# ").Append(bad).Append('\n');
        return sb.ToString();
    }

    /// <summary>Files below a folder in a fixed order. Names that start with a dot are drafts.</summary>
    private static IEnumerable<string> FilesBelow(string folder, string pattern)
        => Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(folder, file).Replace('\\', '/').Split('/').Any(part => part.StartsWith('.')))
            .OrderBy(file => file, StringComparer.Ordinal);

    // T("...") / N("...") calls in C# code: the string argument, when followed by a comma.
    [GeneratedRegex("""\b[TN]\(\s*"((?:[^"\\]|\\.)*)"(?=\s*[,)])""")]
    private static partial Regex CodeText();
}