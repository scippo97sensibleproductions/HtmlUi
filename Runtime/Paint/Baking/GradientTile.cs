#nullable enable
using System;

namespace HtmlUi.Paint;

/// <summary>Where a gradient lies in a larger bitmap, in device px, and on which axes it repeats.</summary>
public readonly record struct GradientTile(float X, float Y, float Width, float Height, bool RepeatX, bool RepeatY)
{
    /// <summary>Turns a point of the bitmap into one of the gradient; false where the gradient does not reach.</summary>
    internal bool TryFold(ref float x, ref float y) => TryFold(ref x, X, Width, RepeatX) && TryFold(ref y, Y, Height, RepeatY);

    /// <summary>One-axis fold: subtracts the tile origin and periods; false outside the tile.</summary>
    private static bool TryFold(ref float at, float start, float size, bool repeats)
    {
        at -= start;
        if (repeats && size > 0f) at -= MathF.Floor(at / size) * size;
        return at >= 0f && at <= size;
    }
}
