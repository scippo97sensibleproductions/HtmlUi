#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>The inline content of a block container, flattened: one string in final form and the items covering it in order.</summary>
internal sealed class InlineContent(string text, InlineItem[] items)
{
    /// <summary>Stands for one atomic box in Text.</summary>
    internal const char AtomicChar = '\uFFFC';

    /// <summary>Flattened text in final form.</summary>
    public string Text => text;

    /// <summary>Items covering the text, in order.</summary>
    public InlineItem[] Items => items;

    /// <summary>The items between two positions, text cut to them; spaces at the end are left out because they hang.</summary>
    public List<InlineItem> Slice(InlinePosition start, InlinePosition end)
    {
        List<InlineItem> slice = [];
        for (int i = start.Item; i <= end.Item && i < items.Length; i++)
        {
            var item = items[i];
            if (item.Kind == InlineItemKind.Text)
            {
                int from = i == start.Item ? Math.Max(item.Start, start.Char) : item.Start;
                int to = i == end.Item ? Math.Min(item.End, end.Char) : item.End;
                if (to > from) slice.Add(item with { Start = from, Length = to - from });
            }
            else if (i < end.Item) slice.Add(item);
        }
        TrimEnd(slice);
        return slice;
    }

    /// <summary>Drops trailing spaces (they hang, per CSS) from the last text items.</summary>
    private void TrimEnd(List<InlineItem> slice)
    {
        for (int i = slice.Count - 1; i >= 0 && slice[i].Kind != InlineItemKind.Atomic; i--)
        {
            var item = slice[i];
            if (item.Kind != InlineItemKind.Text) continue;
            int length = text.AsSpan(item.Start, item.Length).TrimEnd(' ').Length;
            if (length > 0)
            {
                slice[i] = item with { Length = length };
                return;
            }
            slice.RemoveAt(i);
        }
    }
}
