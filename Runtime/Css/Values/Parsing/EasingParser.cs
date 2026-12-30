#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;

namespace HtmlUi.Css;

/// <summary>Parses timing-function keywords and functions so animation shorthand never re-reads strings.</summary>
internal static class EasingParser
{
    /// <summary>Parses one timing function token.</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out Easing? easing)
    {
        easing = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        string lower = t.ToLowerInvariant();
        switch (lower)
        {
            case "linear": easing = Easing.Linear; return true;
            case "ease": easing = Easing.Ease; return true;
            case "ease-in": easing = Easing.EaseIn; return true;
            case "ease-out": easing = Easing.EaseOut; return true;
            case "ease-in-out": easing = Easing.EaseInOut; return true;
            case "step-start":
                easing = new Easing { Kind = EasingKind.Steps, StepCount = 1, StepStart = true };
                return true;
            case "step-end":
                easing = new Easing { Kind = EasingKind.Steps, StepCount = 1, StepStart = false };
                return true;
        }
        if (!ValueTokenizer.TryGetFunctionArgs(t, out string name, out string args)) return false;
        if (name == "cubic-bezier")
        {
            if (!TopLevelSplit.TrySplit(args, ',', out string[] parts) || parts.Length != 4) return false;
            if (!LengthParser.TryParseNumber(parts[0], out float x1)) return false;
            if (!LengthParser.TryParseNumber(parts[1], out float y1)) return false;
            if (!LengthParser.TryParseNumber(parts[2], out float x2)) return false;
            if (!LengthParser.TryParseNumber(parts[3], out float y2)) return false;
            if (x1 < 0f || x1 > 1f || x2 < 0f || x2 > 1f) return false;
            easing = Easing.CubicBezier(x1, y1, x2, y2);
            return true;
        }
        if (name == "steps")
        {
            if (!TopLevelSplit.TrySplit(args, ',', out string[] parts) || parts.Length < 1 || parts.Length > 2) return false;
            if (!LengthParser.TryParseNumber(parts[0], out float countFloat)) return false;
            // (float)int.MaxValue rounds up to 2147483648f, so compare below it or the cast saturates to int.MinValue.
            if (countFloat != Math.Floor(countFloat) || countFloat < 1 || countFloat >= 2147483648f) return false;
            bool start = false;
            if (parts.Length == 2)
            {
                string mode = parts[1].Trim().ToLowerInvariant();
                switch (mode)
                {
                    case "start": case "jump-start": start = true; break;
                    case "end": case "jump-end": start = false; break;
                    default: return false;
                }
            }
            easing = new Easing { Kind = EasingKind.Steps, StepCount = (int)countFloat, StepStart = start };
            return true;
        }
        return false;
    }
}
