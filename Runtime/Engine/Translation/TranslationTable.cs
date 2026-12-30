#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace HtmlUi.Engine;

/// <summary>
/// The texts of one language. A file has one text per line, <c>text in the page = translation</c>;
/// lines that start with # are comments, and a text without a translation stays as it is in the page.
/// </summary>
public sealed class TranslationTable
{
    private const string Separator = " = ";

    /// <summary>Source text (normalized key) to translation.</summary>
    private readonly Dictionary<string, string> texts = new(StringComparer.Ordinal);
    private readonly List<string> badLines = [];

    /// <summary>All texts that have a translation.</summary>
    public IReadOnlyDictionary<string, string> Texts => texts;

    /// <summary>Lines of the file that are neither a comment nor a translation, to show to the translator.</summary>
    public IReadOnlyList<string> BadLines => badLines;

    /// <summary>Reads a translation file.</summary>
    public static TranslationTable Parse(string file)
    {
        var table = new TranslationTable();
        foreach (string raw in (file ?? "").Split('\n'))
        {
            string line = raw.Trim().TrimStart('\uFEFF');
            if (line.Length == 0 || line[0] == '#') continue;
            int at = line.IndexOf(Separator, StringComparison.Ordinal);
            if (at > 0) table.texts[KeyOf(line[..at])] = line[(at + Separator.Length)..].Trim();
            else if (!line.EndsWith(" =", StringComparison.Ordinal)) table.badLines.Add(line);
        }
        return table;
    }

    /// <summary>The translation of a text, or the text itself when there is none. Spaces around it are kept.</summary>
    public string Translate(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || !texts.TryGetValue(KeyOf(text), out string? translated)) return text;
        int start = text.Length - text.TrimStart().Length, end = text.TrimEnd().Length;
        return text[..start] + translated + text[end..];
    }

    /// <summary>The text as it stands in a file: on one line, without spaces around it.</summary>
    public static string KeyOf(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var key = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c is not (' ' or '\t' or '\r' or '\n')) key.Append(c);
            else if (key.Length > 0 && key[^1] != ' ') key.Append(' ');
        }
        return key.ToString().TrimEnd();
    }
}
