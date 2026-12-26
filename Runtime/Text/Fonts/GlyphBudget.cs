#nullable enable
using System;

namespace HtmlUi.Text;

/// <summary>Counts glyph work so a bomb composite fails fast instead of exploding.</summary>
internal sealed class GlyphBudget
{
    private int components;
    private int points;

    /// <summary>Counts one composite component.</summary>
    internal void AddComponent()
    {
        components++;
        if (components > GlyfTable.MaxComponents)
            throw new FormatException($"glyf: composite exceeds {GlyfTable.MaxComponents} components");
    }

    /// <summary>Counts the points of one simple contour.</summary>
    internal void AddPoints(int count)
    {
        points += count;
        if (points > GlyfTable.MaxPoints)
            throw new FormatException($"glyf: outline exceeds {GlyfTable.MaxPoints} points");
    }
}
