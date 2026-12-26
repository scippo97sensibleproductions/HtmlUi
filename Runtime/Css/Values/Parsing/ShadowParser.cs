#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses shadow lists; colour and inset may sit at either end, matching CSS order freedom.</summary>
internal static class ShadowParser
{
    /// <summary>Parses a box-shadow or text-shadow list into Shadow records.</summary>
    public static bool TryParse(string text, in ValueContext context, bool box, out ImmutableArray<Shadow> shadows)
    {
        shadows = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        if (!TopLevelSplit.TrySplit(t, ',', out string[] parts)) return false;
        var list = new List<Shadow>();
        foreach (string part in parts)
        {
            if (!TryParseOne(part, context, box, out Shadow shadow)) return false;
            list.Add(shadow);
        }
        shadows = [.. list];
        return true;
    }

    /// <summary>One shadow: lengths in order, colour and (box only) inset at either end.</summary>
    private static bool TryParseOne(string part, in ValueContext context, bool box, out Shadow shadow)
    {
        shadow = new Shadow { Color = context.CurrentColor };
        string[] tokens = TopLevelSplit.Tokens(part);
        if (tokens.Length == 0) return false;
        var lengths = new List<float>();
        bool colorSeen = false;
        bool insetSeen = false;
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            string lower = token.ToLowerInvariant();
            if (lower == "inset")
            {
                if (!box) return false;
                if (insetSeen) return false;
                // Inset must be first or last.
                if (i != 0 && i != tokens.Length - 1) return false;
                insetSeen = true;
                shadow = shadow with { Inset = true };
                continue;
            }
            if (ColorParser.TryParse(token, context, out Color4 color))
            {
                if (colorSeen) return false;
                if (i != 0 && i != tokens.Length - 1) return false;
                colorSeen = true;
                shadow = shadow with { Color = color };
                continue;
            }
            if (!LengthParser.TryParse(token, context, LengthKeywords.Nothing, false, out Length length)) return false;
            if (length.Kind != LengthKind.Value) return false;
            if (length.Percent != 0f) return false;
            lengths.Add(length.Px);
        }
        int maxLengths = box ? 4 : 3;
        if (lengths.Count < 2 || lengths.Count > maxLengths) return false;
        shadow = shadow with
        {
            OffsetX = lengths[0], OffsetY = lengths[1],
            Blur = lengths.Count > 2 ? lengths[2] : 0f, Spread = lengths.Count > 3 ? lengths[3] : 0f,
        };
        return shadow.Blur >= 0f;
    }
}
