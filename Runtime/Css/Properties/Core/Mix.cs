#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Mixing of two values for animations; t may leave 0..1 when an easing overshoots.</summary>
internal static class Mix
{
    /// <summary>Linear interpolation; <paramref name="t"/> may overshoot outside 0..1.</summary>
    public static float Float(float a, float b, float t) => a + (b - a) * t;

    /// <summary>Interpolation clamped at zero, for sizes that cannot go negative.</summary>
    public static float PositiveFloat(float a, float b, float t) => Math.Max(0f, Float(a, b, t));

    /// <summary>Interpolated and rounded to the nearest integer.</summary>
    public static int Int(int a, int b, float t) => (int)MathF.Round(Float(a, b, t));

    /// <summary>Lengths with different units mix like calc(); keywords such as auto switch halfway.</summary>
    public static Length Length(Length a, Length b, float t)
        => a.Kind == LengthKind.Value && b.Kind == LengthKind.Value
            ? new Length(LengthKind.Value, Float(a.Px, b.Px, t), Float(a.Percent, b.Percent, t))
            : t < 0.5f ? a : b;

    /// <summary>Colours mix premultiplied, so that fading to transparent does not turn grey.</summary>
    public static Color4 Color(Color4 a, Color4 b, float t)
    {
        float alpha = Math.Clamp(Float(a.A, b.A, t), 0f, 1f);
        if (alpha == 0f) return Color4.Transparent;
        float Channel(float x, float y) => Math.Clamp(Float(x * a.A, y * b.A, t) / alpha, 0f, 1f);
        return new Color4(Channel(a.R, b.R), Channel(a.G, b.G), Channel(a.B, b.B), alpha);
    }
}
