#nullable enable
using System;
using System.Text;

namespace HtmlUi.Css;

/// <summary>Substitutes var() references so computed values never carry unresolved variables.</summary>
internal static class VariableResolver
{
    private const int MaxDepth = 16;
    private const int MaxResolvedLength = 65536;

    /// <summary>
    /// Replaces every var() by what the lookup says, or by its fallback when that is null; false when there is neither.
    /// The lookup gives final values, without references.
    /// </summary>
    public static bool TryResolve(string value, Func<string, string?> lookup, out string resolved)
        => TryResolve(value, lookup, 0, out resolved);

    /// <summary>True when the value contains a var() reference and can only be checked per element.</summary>
    internal static bool ContainsVariable(string value) => IndexOfVariable(value, 0) >= 0;

    /// <summary>The depth grows with every fallback inside a fallback.</summary>
    private static bool TryResolve(string value, Func<string, string?> lookup, int depth, out string resolved)
    {
        resolved = string.Empty;
        if (depth > MaxDepth) return false;
        var builder = new StringBuilder(value.Length);
        int copied = 0;
        while (IndexOfVariable(value, copied) is >= 0 and var start)
        {
            builder.Append(value, copied, start - copied);
            if (!TryParseVariable(value, start, out string name, out string? fallback, out copied)) return false;
            if (lookup(name) is { } found) builder.Append(found);
            else if (fallback != null && TryResolve(fallback, lookup, depth + 1, out string replaced)) builder.Append(replaced);
            else return false;
            if (builder.Length > MaxResolvedLength) return false;
        }
        builder.Append(value, copied, value.Length - copied);
        if (builder.Length > MaxResolvedLength) return false;
        resolved = builder.ToString();
        return true;
    }

    /// <summary>The next var( outside strings; the search starts outside of one.</summary>
    private static int IndexOfVariable(string value, int from)
    {
        var reader = new StyleTextReader(value, from);
        while (reader.MoveNext())
        {
            int i = reader.Index;
            if (reader.Current is not ('v' or 'V') || !value.AsSpan(i).StartsWith("var(", StringComparison.OrdinalIgnoreCase)) continue;
            // Must not be the tail of a longer identifier such as "myvar(".
            if (i == 0 || !ValueTokenizer.IsIdentChar(value[i - 1])) return i;
        }
        return -1;
    }

    /// <summary>Reads the reference at the start: its name, the fallback after the first comma, and where it ends.</summary>
    private static bool TryParseVariable(string value, int start, out string name, out string? fallback, out int endIndex)
    {
        name = string.Empty;
        fallback = null;
        endIndex = -1;
        int open = start + 3;
        int comma = -1;
        var reader = new StyleTextReader(value, open);
        while (reader.MoveNext())
        {
            if (reader.Current == ',' && reader.Depth == 1 && comma < 0) comma = reader.Index;
            if (reader.Current != ')' || reader.Depth != 0) continue;
            name = value[(open + 1)..(comma < 0 ? reader.Index : comma)].Trim();
            if (comma >= 0) fallback = value[(comma + 1)..reader.Index].Trim();
            endIndex = reader.End;
            return IsVariableName(name);
        }
        return false;
    }

    /// <summary>True for a well-formed custom property name: <c>--</c> plus at least one identifier character.</summary>
    private static bool IsVariableName(string name)
    {
        if (name.Length < 3 || !name.StartsWith("--", StringComparison.Ordinal)) return false;
        foreach (char c in name)
            if (!ValueTokenizer.IsIdentChar(c)) return false;
        return true;
    }
}
