#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Layout;

/// <summary>Shortens a line that is too wide so that an ellipsis fits behind it.</summary>
internal static class EllipsisCutter
{
    internal const string Ellipsis = "\u2026";

    /// <summary>Slack matching the line breaker, so a line at exactly its measured width is not cut.</summary>
    private const float Tolerance = 0.01f;

    /// <summary>The same line when it fits, otherwise one with an earlier End, a new Width and Ellipsis set.</summary>
    public static InlineLine Cut(InlineContent content, in InlineLine line, InlineWidths widths, float width, LayoutContext context)
    {
        float safeWidth = BoxSizer.Finite(width);
        if (safeWidth < 0f) safeWidth = 0f;
        if (line.Width <= safeWidth + Tolerance) return line;

        var items = content.Items;
        if (items == null || items.Length == 0) return line;
        int firstText = FirstText(items, line.Start.Item, line.End.Item);
        if (firstText < 0) return line;

        var firstBox = items[firstText].Box;
        var measure = new EllipsisMeasure(context);
        if (safeWidth < measure.Of(firstBox))
            return line with { End = line.Start, Width = measure.Of(firstBox), Ellipsis = firstBox, FullEnd = line.End };

        var styleBox = firstBox;
        float pen = 0f;
        int stop = Math.Min(line.End.Item, items.Length - 1);
        for (int i = Math.Max(line.Start.Item, 0); i <= stop; i++)
        {
            var item = items[i];
            switch (item.Kind)
            {
                case InlineItemKind.Open:
                case InlineItemKind.Close:
                    pen += InlineWidths.Edge(item);
                    break;
                case InlineItemKind.Atomic:
                    if (pen + widths.Of(item.Start, item.End) > safeWidth - measure.Of(styleBox))
                        return Finish(content, line, new InlinePosition(i, 0), widths, measure, firstBox);
                    pen += widths.Of(item.Start, item.End);
                    break;
                case InlineItemKind.Text:
                    if (TryKeep(item, i, line, pen, widths, safeWidth, measure, out float keptPen))
                    {
                        pen = keptPen;
                        styleBox = item.Box;
                    }
                    else
                        return Finish(content, line, TextCut(content, line, i, item, pen, widths, safeWidth, measure), widths, measure, firstBox);
                    break;
            }
        }
        return line;
    }

    private static bool TryKeep(in InlineItem item, int index, in InlineLine line, float pen, InlineWidths widths,
        float safeWidth, EllipsisMeasure measure, out float keptPen)
    {
        int from = index == line.Start.Item ? Math.Max(item.Start, line.Start.Char) : item.Start;
        int to = index == line.End.Item ? Math.Min(item.End, line.End.Char) : item.End;
        keptPen = pen;
        if (to <= from) return true;
        float room = safeWidth - measure.Of(item.Box);
        if (pen + widths.Of(from, to) > room) return false;
        keptPen = pen + widths.Of(from, to);
        return true;
    }

    private static InlinePosition TextCut(InlineContent content, in InlineLine line, int index, in InlineItem item, float pen,
        InlineWidths widths, float safeWidth, EllipsisMeasure measure)
    {
        int from = index == line.Start.Item ? Math.Max(item.Start, line.Start.Char) : item.Start;
        int to = index == line.End.Item ? Math.Min(item.End, line.End.Char) : item.End;
        if (to <= from) return new InlinePosition(index, from);
        float room = safeWidth - measure.Of(item.Box);
        float budget = room - pen;
        if (budget < 0f) budget = 0f;
        int n = LargestFit(widths, from, to, budget);
        int adjusted = WholeCharacters(content.Text, from, n);
        return new InlinePosition(index, from + adjusted);
    }

    private static InlineLine Finish(InlineContent content, in InlineLine line, InlinePosition cut, InlineWidths widths,
        EllipsisMeasure measure, LayoutBox firstBox)
    {
        var trimmed = TrimTrailingSpaces(content, cut, line.Start);
        var (pen, styleBox) = PenAndStyle(content, line, trimmed, widths, firstBox);
        float eWidth = measure.Of(styleBox);
        return line with { End = trimmed, Width = pen + eWidth, Ellipsis = styleBox, FullEnd = line.End };
    }

    private static (float Pen, LayoutBox Style) PenAndStyle(InlineContent content, in InlineLine line, InlinePosition cut,
        InlineWidths widths, LayoutBox firstBox)
    {
        var items = content.Items;
        float pen = 0f;
        var style = firstBox;
        int stop = Math.Min(cut.Item, items.Length - 1);
        for (int i = Math.Max(line.Start.Item, 0); i <= stop; i++)
        {
            var item = items[i];
            switch (item.Kind)
            {
                case InlineItemKind.Open:
                case InlineItemKind.Close:
                    pen += InlineWidths.Edge(item);
                    break;
                case InlineItemKind.Atomic:
                    if (i < cut.Item) pen += widths.Of(item.Start, item.End);
                    break;
                case InlineItemKind.Text:
                {
                    int from = i == line.Start.Item ? Math.Max(item.Start, line.Start.Char) : item.Start;
                    int to = i == cut.Item ? Math.Min(item.End, cut.Char) : item.End;
                    if (to > from) { pen += widths.Of(from, to); style = item.Box; }
                    break;
                }
            }
        }
        return (pen, style);
    }

    /// <summary>Moves the cut back over trailing spaces so the ellipsis does not follow blanks.</summary>
    private static InlinePosition TrimTrailingSpaces(InlineContent content, InlinePosition cut, InlinePosition lineStart)
    {
        var items = content.Items;
        var text = content.Text;
        while (true)
        {
            if (cut.Item < lineStart.Item || cut.Item < 0 || cut.Item >= items.Length) break;
            var item = items[cut.Item];
            if (item.Kind == InlineItemKind.Text)
            {
                int from = cut.Item == lineStart.Item ? Math.Max(item.Start, lineStart.Char) : item.Start;
                int to = Math.Min(item.End, cut.Char);
                if (to > from)
                {
                    int trim = to;
                    while (trim > from && text[trim - 1] == ' ') trim--;
                    cut = new InlinePosition(cut.Item, trim);
                    if (trim > from) break;
                }
                else cut = new InlinePosition(cut.Item, from);
                if (cut.Item == lineStart.Item) break;
                if (!StepBack(items, ref cut)) break;
            }
            else
            {
                if (cut.Item == lineStart.Item) break;
                if (!StepBack(items, ref cut)) break;
            }
        }
        return cut;
    }

    /// <summary>Moves a boundary to just before the item at cut.Item; false when an atomic box blocks the way.</summary>
    private static bool StepBack(InlineItem[] items, ref InlinePosition cut)
    {
        if (cut.Item <= 0) return false;
        var prev = items[cut.Item - 1];
        switch (prev.Kind)
        {
            case InlineItemKind.Text:
                cut = new InlinePosition(cut.Item - 1, prev.End);
                return true;
            case InlineItemKind.Open:
            case InlineItemKind.Close:
                cut = new InlinePosition(cut.Item - 1, 0);
                return true;
            default:
                return false;
        }
    }

    /// <summary>First text item index in a range, or -1.</summary>
    private static int FirstText(InlineItem[] items, int start, int end)
    {
        int from = Math.Max(start, 0);
        int to = Math.Min(end, items.Length - 1);
        for (int i = from; i <= to; i++)
            if (items[i].Kind == InlineItemKind.Text) return i;
        return -1;
    }

    /// <summary>Largest character count in [from, to) whose width fits the budget (binary search).</summary>
    private static int LargestFit(InlineWidths widths, int from, int to, float budget)
    {
        int lo = 0;
        int hi = to - from;
        while (lo < hi)
        {
            int mid = lo + (hi - lo + 1) / 2;
            if (widths.Of(from, from + mid) <= budget) lo = mid;
            else hi = mid - 1;
        }
        return lo;
    }

    /// <summary>The largest length up to n that ends between two whole characters as a reader sees them.</summary>
    private static int WholeCharacters(string text, int from, int n)
    {
        int length = 0;
        while (length < n)
        {
            int next = StringInfo.GetNextTextElementLength(text.AsSpan(from + length));
            if (length + next > n) break;
            length += next;
        }
        return length;
    }

    /// <summary>Measures the ellipsis once per box in a row, because its width depends on the style it follows.</summary>
    private sealed class EllipsisMeasure(LayoutContext context)
    {
        private LayoutBox? last;
        private float lastWidth;

        /// <summary>Ellipsis width in the box's style, cached for consecutive boxes.</summary>
        public float Of(LayoutBox box)
        {
            if (box == last) return lastWidth;
            var style = box.Style;
            float w = InlineFont.Of(style, context).Shape(Ellipsis, 0, 1, style).Width;
            last = box;
            lastWidth = BoxSizer.Finite(w);
            if (lastWidth < 0f) lastWidth = 0f;
            return lastWidth;
        }
    }
}
