#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Changes one property in the text of a style attribute and leaves the others as they were written.</summary>
internal static class StyleDeclarations
{
    /// <summary>Sets or, with an empty value, removes one property and returns the new attribute text.</summary>
    internal static string Apply(string current, string property, string value)
    {
        List<string> declarations = Split(current ?? "");
        string? changed = string.IsNullOrEmpty(value) ? null : property + ": " + value;
        int place = declarations.FindLastIndex(IsProperty);
        if (place >= 0 && changed != null) declarations[place] = changed;
        else if (changed != null) declarations.Add(changed);
        for (int i = declarations.Count - 1; i >= 0; i--)
            if (IsProperty(declarations[i]) && !ReferenceEquals(declarations[i], changed)) declarations.RemoveAt(i);
        return string.Join("; ", declarations);

        bool IsProperty(string declaration) => NameOf(declaration).Equals(property,
            property.StartsWith("--", StringComparison.Ordinal) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Splits on semicolons outside quotes and brackets so values like url("a;b") stay whole.</summary>
    private static List<string> Split(string style)
    {
        List<string> result = [];
        int start = 0;
        var reader = new StyleTextReader(style);
        while (reader.MoveNext())
        {
            if (reader.Depth != 0 || reader.Current != ';') continue;
            Add(style.AsSpan(start, reader.Index - start));
            start = reader.End;
        }
        Add(style.AsSpan(start));
        return result;

        void Add(ReadOnlySpan<char> part)
        {
            part = part.Trim();
            if (!part.IsEmpty) result.Add(part.ToString());
        }
    }

    /// <summary>The name of one declaration, behind any comments, or the whole declaration when it has no colon.</summary>
    private static string NameOf(string declaration)
    {
        int start = 0;
        var reader = new StyleTextReader(declaration);
        while (reader.MoveNext())
        {
            if (reader.IsComment) start = reader.End;
            else if (reader.Current == ':') return declaration[start..reader.Index].Trim();
        }
        return declaration[start..].Trim();
    }
}
