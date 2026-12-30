#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Parses every CSS colour notation into sRGB floats so paint never re-validates text.</summary>
internal static class ColorParser
{
    /// <summary>Parses a colour token; bad input returns false instead of throwing.</summary>
    public static bool TryParse(string text, in ValueContext context, out Color4 color)
    {
        color = Color4.Transparent;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        if (t.Equals("transparent", StringComparison.OrdinalIgnoreCase)) return true;
        if (t.Equals("currentcolor", StringComparison.OrdinalIgnoreCase)) { color = context.CurrentColor; return true; }
        if (t[0] == '#') return TryParseHex(t, out color);
        if (TryGetNamed(t, out int rgb)) { color = Color4.FromHex(rgb); return true; }
        if (!ValueTokenizer.TryGetFunctionArgs(t, out string name, out string args)) return false;
        return name switch
        {
            "rgb" or "rgba" => TryParseRgb(args, out color),
            "hsl" or "hsla" => TryParseHsl(args, out color),
            _ => false,
        };
    }

    /// <summary>#RGB, #RGBA, #RRGGBB or #RRGGBBAA.</summary>
    private static bool TryParseHex(string text, out Color4 color)
    {
        color = Color4.Transparent;
        System.ReadOnlySpan<char> span = text.AsSpan(1);
        if (span.Length is not (3 or 4 or 6 or 8)) return false;
        foreach (char c in span)
        {
            if (Digit(c) < 0) return false;
        }
        bool shortForm = span.Length <= 4;
        if (span.Length == 3 || span.Length == 6)
        {
            color = new Color4(HexChannel(0, span, shortForm) / 255f, HexChannel(1, span, shortForm) / 255f, HexChannel(2, span, shortForm) / 255f, 1f);
            return true;
        }
        color = new Color4(HexChannel(0, span, shortForm) / 255f, HexChannel(1, span, shortForm) / 255f, HexChannel(2, span, shortForm) / 255f, HexChannel(3, span, shortForm) / 255f);
        return true;
    }

    /// <summary>Two hex digits of one channel as a byte value.</summary>
    private static int Hex(int channel, ReadOnlySpan<char> digits)
    {
        return Digit(digits[channel * 2]) * 16 + Digit(digits[channel * 2 + 1]);
    }

    /// <summary>One channel's byte value, in short or long hex form.</summary>
    private static int HexChannel(int channel, ReadOnlySpan<char> digits, bool shortForm)
    {
        // Short forms double each nibble (#f = ff); long forms read two digits per channel.
        return shortForm ? Digit(digits[channel]) * 17 : Hex(channel, digits);
    }

    /// <summary>Value of a hex digit, or -1.</summary>
    private static int Digit(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => -1,
    };

    /// <summary>rgb()/rgba() with 0..255 or percentage channels.</summary>
    private static bool TryParseRgb(string args, out Color4 color)
    {
        color = Color4.Transparent;
        if (!TryComponents(args, out string[] channels, out float alpha)) return false;
        if (!TryRgbChannel(channels[0], out float r) || !TryRgbChannel(channels[1], out float g) || !TryRgbChannel(channels[2], out float b)) return false;
        color = new Color4(r, g, b, alpha);
        return true;
    }

    /// <summary>hsl()/hsla() converted to sRGB; saturation and lightness must be percentages.</summary>
    private static bool TryParseHsl(string args, out Color4 color)
    {
        color = Color4.Transparent;
        if (!TryComponents(args, out string[] channels, out float alpha)) return false;
        if (!TryHue(channels[0], out float hue) || !TryPercent01(channels[1], out float saturation) || !TryPercent01(channels[2], out float lightness)) return false;
        float h = ((hue % 360f) + 360f) % 360f;
        float chroma = (1f - Math.Abs(2f * lightness - 1f)) * saturation;
        float hp = h / 60f;
        float x = chroma * (1f - Math.Abs(hp % 2f - 1f));
        (float r, float g, float b) = hp switch
        {
            < 1f => (chroma, x, 0f),
            < 2f => (x, chroma, 0f),
            < 3f => (0f, chroma, x),
            < 4f => (0f, x, chroma),
            < 5f => (x, 0f, chroma),
            _ => (chroma, 0f, x),
        };
        float m = lightness - chroma / 2f;
        color = new Color4(Clamp01(r + m), Clamp01(g + m), Clamp01(b + m), alpha);
        return true;
    }

    /// <summary>The three channels and the opacity, written with commas, or with spaces and a slash.</summary>
    private static bool TryComponents(string args, out string[] channels, out float alpha)
    {
        alpha = 1f;
        channels = TopLevelSplit.Split(args, ',');
        if (channels.Length == 1)
        {
            if (!TopLevelSplit.TryTokensWithSlash(args, out channels)) return false;
            if (channels.Length == 5 && channels[3] == "/") channels = [.. channels[..3], channels[4]];
            else if (channels.Length != 3) return false;
        }
        return channels.Length == 3 || channels.Length == 4 && TryAlpha(channels[3], out alpha);
    }

    /// <summary>One rgb channel: a clamped byte number or a percentage, as 0..1.</summary>
    private static bool TryRgbChannel(string token, out float value01)
    {
        value01 = 0f;
        string t = token.Trim();
        if (t.EndsWith('%'))
        {
            if (!ValueTokenizer.TryParseWholeNumber(t[..^1], out float percent)) return false;
            value01 = Clamp01(percent / 100f);
            return true;
        }
        if (!ValueTokenizer.TryParseWholeNumber(t, out float n)) return false;
        value01 = Clamp(n, 0f, 255f) / 255f;
        return true;
    }

    /// <summary>Alpha: a clamped number or a percentage.</summary>
    private static bool TryAlpha(string token, out float alpha)
    {
        alpha = 1f;
        string t = token.Trim();
        if (t.EndsWith('%'))
        {
            if (!ValueTokenizer.TryParseWholeNumber(t[..^1], out float percent)) return false;
            alpha = Clamp01(percent / 100f);
            return true;
        }
        if (!ValueTokenizer.TryParseWholeNumber(t, out float n)) return false;
        alpha = Clamp01(n);
        return true;
    }

    /// <summary>A hue: a bare number (degrees) or an angle with unit.</summary>
    private static bool TryHue(string token, out float degrees)
        => ValueTokenizer.TryParseWholeNumber(token, out degrees) || LengthParser.TryParseAngle(token, out degrees);

    /// <summary>A percentage as 0..1.</summary>
    private static bool TryPercent01(string token, out float value)
    {
        value = 0f;
        string t = token.Trim();
        if (!t.EndsWith('%')) return false;
        if (!ValueTokenizer.TryParseWholeNumber(t[..^1], out float percent)) return false;
        value = Clamp01(percent / 100f);
        return true;
    }

    // Colour names are ASCII keywords; fold A-Z by hand so the lookup key is canonical without a locale (CA1308).
    private static bool TryGetNamed(string name, out int rgb)
    {
        rgb = 0;
        if (NamedColors.All.TryGetValue(name, out int value)) { rgb = value; return true; }
        bool hasUpper = false;
        foreach (char c in name)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return false;
        var chars = name.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return NamedColors.All.TryGetValue(new string(chars), out rgb);
    }

    /// <summary>Clamps to 0..1.</summary>
    private static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);

    /// <summary>Clamps to a range.</summary>
    private static float Clamp(float v, float lo, float hi) => Math.Clamp(v, lo, hi);
}
