#nullable enable
using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Reads one @media feature through a table with one row per feature, so adding a feature is adding a row.</summary>
internal static class MediaFeatureTable
{
    private const float PxPerEm = 16f;
    private const float SameSize = 0.5f;
    private const string KnownNamesHint = "use min-width, max-width, width, min-height, max-height, height, orientation, "
        + "prefers-reduced-motion, hover or pointer";

    /// <summary>Feature rows by name — the one table that knows which @media features exist.</summary>
    private static readonly FrozenDictionary<string, Row> Rows = CreateRows();

    // Length features carry no keywords; keyword features carry every value a browser accepts for them.
    private static FrozenDictionary<string, Row> CreateRows() => new Dictionary<string, Row>
    {
        ["min-width"] = new(static (in e, in f) => e.Width >= f.Value),
        ["max-width"] = new(static (in e, in f) => e.Width <= f.Value),
        ["width"] = new(static (in e, in f) => Math.Abs(e.Width - f.Value) <= SameSize) { Exists = Always },
        ["min-height"] = new(static (in e, in f) => e.Height >= f.Value),
        ["max-height"] = new(static (in e, in f) => e.Height <= f.Value),
        ["height"] = new(static (in e, in f) => Math.Abs(e.Height - f.Value) <= SameSize) { Exists = Always },
        ["orientation"] = new(static (in e, in f) => (e.Width > e.Height) == (f.Text == "landscape"), "landscape", "portrait") { Exists = Always },
        ["prefers-reduced-motion"] = new(static (in e, in f) => e.ReducedMotion == (f.Text == "reduce"), "reduce", "no-preference") { Exists = static (in e, in _) => e.ReducedMotion },
        ["hover"] = new(static (in _, in f) => f.Text == "hover", "hover", "none") { Exists = Always },
        ["pointer"] = new(static (in _, in f) => f.Text == "fine", "fine", "coarse", "none") { Exists = Always },
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Exists test for features that are always present without a value, such as (hover).</summary>
    private static bool Always(in MediaEnvironment environment, in MediaFeature feature) => true;

    /// <summary>
    /// Turns one feature text into a <see cref="MediaFeature"/>; on bad input the feature is invalid and
    /// <paramref name="problem"/>/<paramref name="hint"/> describe it, so the caller can report and carry on reading.
    /// </summary>
    internal static MediaFeature Read(string name, string? value, out string? problem, out string? hint)
    {
        problem = null;
        hint = null;
        string key = ToLowerAscii((name ?? "").Trim());
        if (!Rows.TryGetValue(key, out Row? row))
        {
            problem = $"unknown @media feature ({key})";
            hint = KnownNamesHint;
            return MediaFeature.Broken;
        }
        if (value == null && row.Exists != null) return new MediaFeature(row.Exists, 0f, null);
        string word = value == null ? "" : ToLowerAscii(value.Trim());
        if (row.Keywords.Length == 0 && TryLength(word, out float px)) return new MediaFeature(row.Test, px, null);
        if (Array.IndexOf(row.Keywords, word) >= 0) return new MediaFeature(row.Test, 0f, word);
        problem = $"bad @media value \"{value ?? ""}\" for ({key})";
        hint = row.Keywords.Length == 0 ? "use a length such as 600px" : "use " + string.Join(" or ", row.Keywords);
        return MediaFeature.Broken;
    }

    // px, em and rem (16px) are accepted; a unit is required unless the number is zero, and negatives never are.
    private static bool TryLength(string value, out float px)
    {
        px = 0f;
        if (!ValueTokenizer.TryReadDimension(value, out float number, out string unit) || number < 0f) return false;
        if (unit.Equals("px", StringComparison.OrdinalIgnoreCase)) px = number;
        else if (unit.Equals("em", StringComparison.OrdinalIgnoreCase) || unit.Equals("rem", StringComparison.OrdinalIgnoreCase)) px = number * PxPerEm;
        else if (unit.Length == 0 && number == 0f) px = 0f;
        else px = float.NaN;
        return float.IsFinite(px);
    }

    // Feature names and values are ASCII keywords; fold A-Z by hand so no locale enters the key (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    private sealed record Row(MediaTest Test, params string[] Keywords)
    {
        /// <summary>What the feature means without a value, such as (hover); null when it needs one.</summary>
        public MediaTest? Exists { get; init; }
    }
}
