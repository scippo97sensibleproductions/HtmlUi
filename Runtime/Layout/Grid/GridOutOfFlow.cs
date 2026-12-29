#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// Absolutely positioned children of a grid take no cells. One that names lines is positioned against the area between
/// them, when the grid is its containing block.
/// </summary>
internal static class GridOutOfFlow
{
    /// <summary>Sets the static position and the area of every out-of-flow child.</summary>
    public static void Place(LayoutBox container, GridTracks columns, GridTracks rows, float contentWidth, float contentHeight)
    {
        foreach (var child in container.ChildList)
        {
            if (!child.IsOutOfFlow) continue;
            var style = child.Style;
            var (left, right) = Edges(container, columns, style.GridColumnStart, style.GridColumnEnd, contentWidth);
            var (top, bottom) = Edges(container, rows, style.GridRowStart, style.GridRowEnd, contentHeight);
            child.GridArea = new ContainingBlock(left, top, BoxSizer.NonNegative(right - left), BoxSizer.NonNegative(bottom - top));

            // Without insets the box is aligned in that area too, or in the content box of a grid that does not hold it.
            var room = IsHeldBy(child, container) ? child.GridArea
                : new ContainingBlock(container.ContentX, container.ContentY, contentWidth, contentHeight);
            child.StaticAlignX = Fraction(GridItems.JustifyOf(child, container));
            child.StaticAlignY = Fraction(GridItems.AlignOf(child, container));
            child.StaticX = room.X + child.StaticAlignX * room.Width;
            child.StaticY = room.Y + child.StaticAlignY * room.Height;
        }
    }

    /// <summary>True when the grid is the containing block of its out-of-flow child.</summary>
    public static bool IsHeldBy(LayoutBox child, LayoutBox grid)
        => child.Style.Position == Position.Fixed ? ContainingBlockRules.ForFixed(grid) : ContainingBlockRules.ForAbsolute(grid);

    /// <summary>From one line to the other; an edge without a line is the padding edge of the container.</summary>
    private static (float Start, float End) Edges(LayoutBox container, GridTracks tracks, GridLine start, GridLine end, float contentSize)
    {
        int? first = GridRequest.IndexOf(start, tracks.Written) + tracks.Lead, last = GridRequest.IndexOf(end, tracks.Written) + tracks.Lead;
        if (first > last) (first, last) = (last, first);
        if (first == last) last = null;
        float content = tracks.Axis.ContentStart(container);
        float border = tracks.Axis.Pick(container.Border.Left, container.Border.Top);
        float padding = tracks.Axis.Pick(container.Padding.Left + container.Padding.Right, container.Padding.Top + container.Padding.Bottom);
        int count = tracks.List.Count;
        // Lines outside of the grid do not exist, and an absolute box does not make new ones.
        float from = first is not { } a || a < 0 || a > count || count == 0 ? border
            : content + (a < count ? tracks.List[a].Position : tracks.List[^1].Position + tracks.List[^1].Size);
        float to = last is not { } b || b < 0 || b > count || count == 0 ? border + padding + contentSize
            : content + (b > 0 ? tracks.List[b - 1].Position + tracks.List[b - 1].Size : tracks.List[0].Position);
        return (from, to);
    }

    private static float Fraction(Align align) => align switch
    {
        Align.Center => 0.5f,
        Align.End => 1f,
        _ => 0f,
    };
}
