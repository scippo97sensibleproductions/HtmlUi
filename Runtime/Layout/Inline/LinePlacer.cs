#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>
/// Places the lines of one container from left to right, in coordinates of the container's border box. Text goes as
/// fragments to the box that owns it, inline boxes report the area they cover to the bounds.
/// </summary>
internal sealed class LinePlacer(InlineContent content, InlineWidths widths, LayoutBox container, LayoutContext context, InlineBoxBounds bounds)
{
    /// <summary>Left border edge of every inline box that is open at the pen.</summary>
    private readonly Dictionary<LayoutBox, float> open = [];
    private LineVerticals verticals = LineVerticals.Empty;
    private float top;
    private float pen;

    /// <summary>Walks one line left to right: opens/closes inline boxes, fragments text, positions atomics.</summary>
    public void Place(in InlineLine line, List<InlineItem> items, LineVerticals lineVerticals, LineAlignment alignment, float lineTop)
    {
        (verticals, top) = (lineVerticals, lineTop);
        pen = container.ContentX + alignment.Start;
        open.Clear();
        if (items.Count > 0) Resume(items[0]);
        foreach (var item in items) PlaceItem(item, alignment.ExtraPerSpace);
        if (line.Ellipsis is { } box) pen += AddText(box, EllipsisCutter.Ellipsis, 0, EllipsisCutter.Ellipsis.Length, 0f);
        foreach (var (box2, left) in open) Cover(box2, left);
    }

    /// <summary>Boxes that began on an earlier line go on at the pen, without their left edge.</summary>
    private void Resume(in InlineItem first)
    {
        var box = first.Kind == InlineItemKind.Close ? first.Box : first.Owner;
        for (; box != null && box != container; box = box.Parent) open[box] = pen;
    }

    /// <summary>Advances the pen across one item and records boxes/fragments.</summary>
    private void PlaceItem(in InlineItem item, float extraPerSpace)
    {
        var box = item.Box;
        switch (item.Kind)
        {
            case InlineItemKind.Open:
                pen += box.Margin.Left;
                open[box] = pen;
                pen += box.Border.Left + box.Padding.Left;
                break;
            case InlineItemKind.Close:
                pen += box.Padding.Right + box.Border.Right;
                if (open.Remove(box, out float left)) Cover(box, left);
                pen += box.Margin.Right;
                break;
            case InlineItemKind.Text:
                AddText(box, content.Text, item.Start, item.Length, extraPerSpace, extraPerSpace == 0f ? widths.ShapedAt(item.Start, item.Length) : null);
                var span = content.Text.AsSpan(item.Start, item.Length);
                pen += widths.Of(item.Start, item.End) + extraPerSpace * (span.Count(' ') + span.Count('\u00A0'));
                break;
            case InlineItemKind.Atomic:
                box.X = BoxSizer.Finite(pen + box.Margin.Left);
                box.Y = BoxSizer.Finite(top + verticals.Of(box) + box.Margin.Top);
                pen += widths.Of(item.Start, item.End);
                break;
            case InlineItemKind.OutOfFlow:
                (box.StaticX, box.StaticY) = (BoxSizer.Finite(pen), top);
                break;
        }
    }

    /// <summary>Adds a fragment at the pen and returns its width; without a font there is nothing to show.</summary>
    private float AddText(LayoutBox textBox, string text, int start, int length, float extraPerSpace, ShapedText? shaped = null)
    {
        var style = textBox.Style;
        var owner = textBox.Parent!;
        var font = InlineFont.Of(style, context);
        if (font.Stack == null) return 0f;
        shaped ??= font.Shape(text, start, length, style, extraPerSpace);
        float baseline = BoxSizer.Finite(top + verticals.Of(owner));
        owner.FragmentList.Add(new TextFragment
        {
            Shaped = shaped,
            Style = style,
            Element = owner.Element,
            X = BoxSizer.Finite(pen),
            Width = shaped.Width,
            BaselineY = baseline,
            Top = baseline - font.Ascent,
            Height = font.Ascent + font.Descent,
        });
        return shaped.Width;
    }

    /// <summary>An inline box is as high as its font plus its own padding and border, whatever stands in it.</summary>
    private void Cover(LayoutBox box, float left)
    {
        var font = InlineFont.Of(box.Style, context);
        float baseline = top + verticals.Of(box);
        bounds.Include(box, left, baseline - font.Ascent - box.Padding.Top - box.Border.Top,
            pen, baseline + font.Descent + box.Padding.Bottom + box.Border.Bottom);
    }
}
