#nullable enable
using System;
using System.Text;

namespace HtmlUi.Css;

/// <summary>Text work on one raw declaration value: comments, the !important flag, value boundaries.</summary>
internal static class DeclarationValue
{
    /// <summary>Removes comments outside strings, replacing each with a space.</summary>
    internal static string StripComments(string raw)
    {
        if (!raw.Contains("/*", StringComparison.Ordinal)) return raw;
        var sb = new StringBuilder(raw.Length);
        var reader = new StyleTextReader(raw);
        while (reader.MoveNext())
        {
            if (reader.IsComment) sb.Append(' ');
            else sb.Append(raw, reader.Index, reader.End - reader.Index);
        }
        return sb.ToString();
    }

    /// <summary>Finds and removes a trailing !important; whitespace may sit between '!' and the word.</summary>
    internal static string ExtractImportant(string value, out bool important)
    {
        important = false;
        const string word = "important";
        string trimmed = value.TrimEnd();
        if (!trimmed.EndsWith(word, StringComparison.OrdinalIgnoreCase)) return trimmed;
        string before = trimmed[..^word.Length].TrimEnd();
        if (!before.EndsWith('!')) return trimmed;
        important = true;
        return before[..^1].TrimEnd();
    }

    /// <summary>Index of the first top-level ':' in raw text, or -1; strings, comments and brackets are skipped.</summary>
    internal static int FirstTopLevelColon(string value)
    {
        var reader = new StyleTextReader(value);
        while (reader.MoveNext())
            if (reader.Depth == 0 && reader.Current == ':') return reader.Index;
        return -1;
    }

    /// <summary>Last line break before an index that sits outside comments and strings, or -1.</summary>
    internal static int LastLineBreakBefore(string raw, int before)
    {
        int last = -1;
        var reader = new StyleTextReader(raw);
        while (reader.MoveNext() && reader.Index < before)
            if (reader.Current == '\n') last = reader.Index;
        return last;
    }
}
