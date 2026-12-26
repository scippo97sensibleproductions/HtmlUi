#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>Parses a gradient function into a GradientImage by delegating prelude and stops.</summary>
internal static class GradientParser
{
    /// <summary>Parses a gradient function token into a GradientImage.</summary>
    public static bool TryParse(string text, in ValueContext context, [NotNullWhen(true)] out GradientImage? gradient)
    {
        gradient = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        if (!ValueTokenizer.TryGetFunctionArgs(t, out string name, out string args)) return false;
        bool repeating = name.StartsWith("repeating-", StringComparison.Ordinal);
        string kind = repeating ? name["repeating-".Length..] : name;
        if (!TopLevelSplit.TrySplit(args, ',', out string[] parts) || parts.Length == 0) return false;
        GradientImage? image;
        bool hasPrelude;
        bool isValid = kind switch
        {
            "linear-gradient" => GradientPreludes.TryLinear(parts[0], out image, out hasPrelude),
            "radial-gradient" => GradientPreludes.TryRadial(parts[0], context, out image, out hasPrelude),
            "conic-gradient" => GradientPreludes.TryConic(parts[0], context, out image, out hasPrelude),
            _ => Unknown(out image, out hasPrelude),
        };
        if (!isValid || image == null) return false;
        var stops = new List<GradientStop>();
        for (int i = hasPrelude ? 1 : 0; i < parts.Length; i++)
            if (!GradientStopParser.TryParse(parts[i], context, image is ConicGradient, stops)) return false;
        if (stops.Count < 2) return false;
        gradient = image with { Repeating = repeating, Stops = [.. stops] };
        return true;
    }

    private static bool Unknown([NotNullWhen(true)] out GradientImage? image, out bool hasPrelude)
    {
        image = null;
        hasPrelude = false;
        return false;
    }
}
