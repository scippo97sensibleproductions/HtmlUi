#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>Picks the nearest element in a given direction.</summary>
internal static class SpatialNavigation
{
    /// <summary>Smallest centre advance in px that counts as being in the direction.</summary>
    private const double MinAdvancePx = 1.0;

    /// <summary>Weight of the sideways gap relative to the forward gap.</summary>
    private const double AcrossWeight = 2.0;

    /// <summary>
    /// Index of the lowest-scoring candidate whose centre lies at least 1 px ahead of
    /// <paramref name="from"/>, or -1 when none qualifies. Score is the forward edge gap
    /// plus twice the sideways gap; ties go to the smaller centre offset across the axis,
    /// then to the lower index.
    /// </summary>
    public static int Nearest(PageRect from, IReadOnlyList<PageRect> candidates, NavDirection direction)
    {
        if (candidates is null || !IsFinite(from)) return -1;
        if (direction is not (NavDirection.Left or NavDirection.Right or NavDirection.Up or NavDirection.Down))
            return -1;

        double fromCenterX = from.CenterX;
        double fromCenterY = from.CenterY;
        int bestIndex = -1;
        double bestScore = double.MaxValue;
        double bestOffset = double.MaxValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            PageRect candidate = candidates[i];
            if (!IsFinite(candidate)) continue;

            double along;
            double across;
            double offset;
            switch (direction)
            {
                case NavDirection.Right:
                    if (candidate.CenterX - fromCenterX < MinAdvancePx) continue;
                    along = Math.Max(0.0, (double)candidate.X - from.Right);
                    across = GapBetween(from.Y, from.Bottom, candidate.Y, candidate.Bottom);
                    offset = Math.Abs(candidate.CenterY - fromCenterY);
                    break;
                case NavDirection.Left:
                    if (fromCenterX - candidate.CenterX < MinAdvancePx) continue;
                    along = Math.Max(0.0, (double)from.X - candidate.Right);
                    across = GapBetween(from.Y, from.Bottom, candidate.Y, candidate.Bottom);
                    offset = Math.Abs(candidate.CenterY - fromCenterY);
                    break;
                case NavDirection.Down:
                    if (candidate.CenterY - fromCenterY < MinAdvancePx) continue;
                    along = Math.Max(0.0, (double)candidate.Y - from.Bottom);
                    across = GapBetween(from.X, from.Right, candidate.X, candidate.Right);
                    offset = Math.Abs(candidate.CenterX - fromCenterX);
                    break;
                default:
                    if (fromCenterY - candidate.CenterY < MinAdvancePx) continue;
                    along = Math.Max(0.0, (double)from.Y - candidate.Bottom);
                    across = GapBetween(from.X, from.Right, candidate.X, candidate.Right);
                    offset = Math.Abs(candidate.CenterX - fromCenterX);
                    break;
            }

            double score = along + AcrossWeight * across;
            if (bestIndex < 0 || score < bestScore || (score == bestScore && offset < bestOffset))
            {
                bestIndex = i;
                bestScore = score;
                bestOffset = offset;
            }
        }

        return bestIndex;
    }

    /// <summary>Distance between two ranges on one axis, or 0 when they overlap or touch.</summary>
    private static double GapBetween(float aMin, float aMax, float bMin, float bMax)
    {
        if (aMax <= bMin) return (double)bMin - aMax;
        if (bMax <= aMin) return (double)aMin - bMax;
        return 0.0;
    }

    /// <summary>True when every component is a usable number.</summary>
    private static bool IsFinite(in PageRect rect)
        => float.IsFinite(rect.X) && float.IsFinite(rect.Y) && float.IsFinite(rect.Width) && float.IsFinite(rect.Height);
}
