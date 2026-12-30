#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Finds what somebody probably meant by an unknown name, for the hints in error messages.</summary>
public static class NameSuggestion
{
    private const int MaxUnknownLength = 40;
    private const int MaxDistance = 2;

    /// <summary>The known name that takes the fewest typing errors to turn into the unknown one; null when none is close.</summary>
    public static string? Best(string unknownName, IEnumerable<string> knownNames)
    {
        ArgumentNullException.ThrowIfNull(knownNames);
        if (string.IsNullOrEmpty(unknownName) || unknownName.Length > MaxUnknownLength) return null;
        string? best = null;
        int bestDistance = MaxDistance + 1;
        foreach (string known in knownNames)
        {
            if (Math.Abs(known.Length - unknownName.Length) >= bestDistance) continue;
            int distance = Distance(unknownName, known);
            if (distance < bestDistance && distance * 2 <= unknownName.Length) (best, bestDistance) = (known, distance);
        }
        return best;
    }

    /// <summary>How many characters must be added, removed or replaced; case does not count.</summary>
    private static int Distance(string a, string b)
    {
        int[] previous = new int[b.Length + 1], current = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) previous[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                current[j] = Math.Min(Math.Min(previous[j], current[j - 1]) + 1, previous[j - 1] + cost);
            }
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }
}
