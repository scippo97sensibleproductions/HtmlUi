#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Horizontal place of a line in its container: where it starts and what justification adds to every space.</summary>
internal readonly record struct LineAlignment(float Start, float ExtraPerSpace)
{
    /// <summary>Start offset per text-align; justified lines split the free space over their spaces.</summary>
    public static LineAlignment Of(TextAlign align, in InlineLine line, bool isLast, List<InlineItem> items, string text, float width)
        => Of(align, rtl: false, line, isLast, items, text, width);

    /// <summary>With direction: start/end and the default alignment follow the reading direction.</summary>
    public static LineAlignment Of(TextAlign align, bool rtl, in InlineLine line, bool isLast, List<InlineItem> items, string text, float width)
    {
        if (rtl) align = align switch
        {
            TextAlign.Left => TextAlign.Right,
            TextAlign.Right => TextAlign.Left,
            _ => align,
        };
        float free = Math.Max(0f, width - line.Width);
        switch (align)
        {
            case TextAlign.Right: return new(free, 0f);
            case TextAlign.Center: return new(free / 2f, 0f);
            case TextAlign.Justify when !isLast && !line.ForcedEnd:
                int spaces = 0;
                foreach (var item in items)
                {
                    if (item.Kind != InlineItemKind.Text) continue;
                    var span = text.AsSpan(item.Start, item.Length);
                    spaces += span.Count(' ') + span.Count('\u00A0');
                }
                return new(0f, spaces > 0 ? free / spaces : 0f);
            default: return default;
        }
    }
}
