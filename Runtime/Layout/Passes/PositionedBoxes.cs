#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Moves relative boxes and lays out and places absolute and fixed ones, top-down, because a containing block must be final first.</summary>
internal sealed class PositionedBoxes(IBoxLayout boxes)
{
    /// <summary>Places every positioned box under root; the viewport is the block of last resort.</summary>
    public void Apply(LayoutBox root)
    {
        var viewport = new ContainingBlock(0f, 0f,
            BoxSizer.NonNegative(BoxSizer.Finite(boxes.Context.ViewportWidth)),
            BoxSizer.NonNegative(BoxSizer.Finite(boxes.Context.ViewportHeight)));
        Walk(root, 0f, 0f, viewport, viewport);
    }

    /// <summary>Top-down walk carrying the current containing blocks; children are placed before descending.</summary>
    private void Walk(LayoutBox box, float x, float y, ContainingBlock absolute, ContainingBlock fixedBlock)
    {
        if (ContainingBlockRules.ForAbsolute(box)) absolute = ContainingBlock.Of(box, x, y);
        if (ContainingBlockRules.ForFixed(box)) fixedBlock = ContainingBlock.Of(box, x, y);
        var children = box.ChildList;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutBox child = children[i];
            if (child.IsOutOfFlow)
            {
                ContainingBlock block = child.Style.Position == Position.Fixed ? fixedBlock : absolute;
                if (box.IsGrid && GridOutOfFlow.IsHeldBy(child, box))
                    block = child.GridArea with { X = BoxSizer.Finite(x + child.GridArea.X), Y = BoxSizer.Finite(y + child.GridArea.Y) };
                Place(child, x, y, block);
            }
            else RelativeOffset.Apply(child);
            Walk(child, x + child.X, y + child.Y, absolute, fixedBlock);
        }
    }

    /// <summary>Lays out one out-of-flow child against its containing block, then places it by its insets.</summary>
    private void Place(LayoutBox child, float parentX, float parentY, ContainingBlock block)
    {
        (child.ShiftX, child.ShiftY) = (0f, 0f);
        boxes.ResolveEdges(child, block.Width);
        InsetPlacement h = InsetPlacement.Of(child, BoxAxis.X, block, parentX + child.StaticX, child.StaticAlignX);
        InsetPlacement v = InsetPlacement.Of(child, BoxAxis.Y, block, parentY + child.StaticY, child.StaticAlignY);
        BoxResult result = boxes.Layout(child, new LayoutInput(
            block.Width, block.Height, h.Available, WidthMode.ShrinkToFit, h.StretchedSize(child), v.StretchedSize(child)));
        h.Apply(child, BoxAxis.X.SizeOf(result), parentX);
        v.Apply(child, BoxAxis.Y.SizeOf(result), parentY);
    }
}
