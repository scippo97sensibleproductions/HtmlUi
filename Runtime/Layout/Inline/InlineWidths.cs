#nullable enable
using System;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>Widths of any part of the inline content in constant time; every text item is shaped once, as a whole.</summary>
internal sealed class InlineWidths
{
    private readonly float[] before;
    private readonly InlineContent content;
    private readonly ShapedText?[] shapedByStart;
    private readonly int[] shapedLengthByStart;

    /// <summary>Shapes every text item once and builds the prefix-width table.</summary>
    public InlineWidths(InlineContent content, LayoutContext context, Func<LayoutBox, float> atomicWidth)
        : this(content, new ShapedText?[content.Text.Length + 1], new int[content.Text.Length + 1])
    {
        foreach (var item in content.Items)
        {
            if (item.Kind == InlineItemKind.Text) AddText(content.Text, item, context);
            else if (item.Kind == InlineItemKind.Atomic) before[item.End] = before[item.Start] + BoxSizer.Finite(atomicWidth(item.Box));
        }
    }

    private InlineWidths(InlineContent content, ShapedText?[] shapedByStart, int[] shapedLengthByStart)
    {
        this.content = content;
        this.shapedByStart = shapedByStart;
        this.shapedLengthByStart = shapedLengthByStart;
        before = new float[content.Text.Length + 1];
    }

    /// <summary>The same shaped text with prefix widths for other atomic widths, without shaping again.</summary>
    public InlineWidths WithAtomicWidths(Func<LayoutBox, float> atomicWidth)
    {
        var widths = new InlineWidths(content, shapedByStart, shapedLengthByStart);
        foreach (var item in content.Items)
        {
            if (item.Kind == InlineItemKind.Text) widths.FillPrefixes(item, shapedByStart[item.Start]!);
            else if (item.Kind == InlineItemKind.Atomic) widths.before[item.End] = widths.before[item.Start] + BoxSizer.Finite(atomicWidth(item.Box));
        }
        return widths;
    }

    /// <summary>The shaped run of the text item at <paramref name="start"/> of exactly <paramref name="length"/>, if it was shaped here whole.
    /// A line may hold only part of an item, so a different length must shape again.</summary>
    public ShapedText? ShapedAt(int start, int length)
        => start >= 0 && start < shapedByStart.Length && shapedLengthByStart[start] == length ? shapedByStart[start] : null;

    /// <summary>Width of the characters from start up to end, without the edges of inline boxes.</summary>
    public float Of(int start, int end) => before[end] - before[start];

    /// <summary>Room an Open or Close item takes; 0 for every other kind.</summary>
    public static float Edge(in InlineItem item) => item.Kind switch
    {
        InlineItemKind.Open => item.Box.Margin.Left + item.Box.Border.Left + item.Box.Padding.Left,
        InlineItemKind.Close => item.Box.Margin.Right + item.Box.Border.Right + item.Box.Padding.Right,
        _ => 0f,
    };

    /// <summary>Shapes one text item, remembers the run, and fills its prefix widths from glyph clusters.</summary>
    private void AddText(string text, in InlineItem item, LayoutContext context)
    {
        var shaped = InlineFont.Of(item.Box.Style, context).Shape(text, item.Start, item.Length, item.Box.Style);
        shapedByStart[item.Start] = shaped;
        shapedLengthByStart[item.Start] = item.Length;
        FillPrefixes(item, shaped);
    }

    /// <summary>Fills prefix widths from glyph clusters of an already shaped run.</summary>
    private void FillPrefixes(in InlineItem item, ShapedText shaped)
    {
        float origin = before[item.Start];
        before[item.End] = origin + BoxSizer.Finite(shaped.Width);
        int next = item.End;
        for (int g = shaped.Glyphs.Length - 1; g >= 0; g--)
        {
            // Characters without a glyph of their own (second half of a surrogate pair, joiners) end where the next glyph starts.
            for (int c = shaped.Glyphs[g].Cluster + 1; c < next; c++) before[c] = before[next];
            next = shaped.Glyphs[g].Cluster;
            before[next] = origin + shaped.Glyphs[g].X;
        }
        for (int c = item.Start; c < next; c++) before[c] = origin;
    }
}
