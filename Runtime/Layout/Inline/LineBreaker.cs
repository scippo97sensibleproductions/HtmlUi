#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Fills lines with units; a unit wider than the line stands alone and overflows.</summary>
internal static class LineBreaker
{
    /// <summary>Hides rounding noise when content is laid out at exactly its own measured width.</summary>
    private const float Tolerance = 0.01f;

    /// <summary>Greedy fill: a unit that does not fit (trailing space free) starts the next line.</summary>
    public static List<InlineLine> Break(List<InlineUnit> units, float width)
    {
        List<InlineLine> lines = [];
        int first = 0;
        float pen = 0f;
        for (int i = 0; i < units.Count; i++)
        {
            var unit = units[i];
            if (i > first && pen + unit.Width - unit.TrailingSpace > width + Tolerance)
            {
                lines.Add(LineOf(units, first, i - 1, pen));
                first = i;
                pen = 0f;
            }
            pen += unit.Width;
            if (!unit.ForcedEnd && i < units.Count - 1) continue;
            lines.Add(LineOf(units, first, i, pen));
            first = i + 1;
            pen = 0f;
        }
        return lines;
    }

    /// <summary>Builds a line record over a unit range, its width without hanging trailing space.</summary>
    private static InlineLine LineOf(List<InlineUnit> units, int first, int last, float width)
        => new(units[first].Start, units[last].End, width - units[last].TrailingSpace, units[last].ForcedEnd);
}
