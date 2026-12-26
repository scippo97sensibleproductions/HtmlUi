#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>Maps a device-space point to a gradient coordinate, and says how many device px one gradient unit spans there.</summary>
internal abstract class GradientSampler
{
    /// <summary>The sampler for one kind of gradient over a box of a device size; scale converts CSS px inside it. A new kind is one line here.</summary>
    public static GradientSampler For(GradientImage image, float w, float h, float scale) => image switch
    {
        RadialGradient g => new RadialSampler(w, h, g.CenterX, g.CenterY, g.Circle, scale),
        ConicGradient g => new ConicSampler(w, h, g, scale),
        LinearGradient g => new LinearSampler(w, h, g.AngleDeg, g.Corner),
        _ => throw new ArgumentException($"no sampler for {image.GetType().Name}", nameof(image)),
    };

    /// <summary>True when the last colour meets the first one at an edge that has to be smoothed.</summary>
    public virtual bool HasSeam => false;

    /// <summary>The only direction in which the colours change, or null when they change in both.</summary>
    public virtual GradientAxis? OnlyAxis => null;

    /// <summary>Gradient length in device px; px stops are measured along it.</summary>
    public abstract float Length { get; }

    /// <summary>Gradient coordinate (0..1, or conic turns) at a device-space point.</summary>
    public abstract float Sample(float x, float y);

    /// <summary>Device px per gradient unit at a point; turns a stop distance into a pixel tolerance.</summary>
    public abstract float PixelsPerUnitAt(float x, float y);

    /// <summary>Resolves a centre length: the px part is CSS px (scaled), the percent part is of the device size.</summary>
    protected static float ResolveCenter(Length len, float basis, float scale, float fallback) =>
        len.Kind == LengthKind.Value ? len.Px * scale + len.Percent / 100f * basis : fallback;

    /// <summary>CSS gradient angle for a corner keyword: with o = atan2(h, w), the line points at that corner.</summary>
    protected static float CornerAngle(GradientCorner corner, float w, float h)
    {
        float o = MathF.Atan2(h, w) * 180f / MathF.PI;
        return corner switch
        {
            GradientCorner.TopLeft => 360f - o,
            GradientCorner.TopRight => o,
            GradientCorner.BottomRight => 180f - o,
            GradientCorner.BottomLeft => 180f + o,
            _ => 0f,
        };
    }
}
