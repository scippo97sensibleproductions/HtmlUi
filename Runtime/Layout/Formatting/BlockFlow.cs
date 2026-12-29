#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>Vertical flow state for one block container while its children are placed in order.</summary>
internal sealed class BlockFlow
{
    private readonly LayoutBox box;
    private readonly ContentSpace space;
    private readonly IBoxLayout boxes;
    private float bottom;
    private MarginStrut pending;
    private MarginStrut topMargin;
    private bool atTop;
    private float? firstBaseline;
    private float? lastBaseline;

    /// <summary>Starts at the content top; whether margins pass out is decided by the container's edges.</summary>
    internal BlockFlow(LayoutBox box, in ContentSpace space, IBoxLayout boxes)
    {
        this.box = box;
        this.space = space;
        this.boxes = boxes;
        bottom = box.ContentY;
        atTop = MarginCollapsing.PassTop(box);
    }

    /// <summary>Top edge the next margin or box meets: the container top while margins still pass out, else after the collapsed margins.</summary>
    private float NextTop => atTop ? box.ContentY : bottom + pending.Sum;

    /// <summary>Places one child; out-of-flow children only receive a static position.</summary>
    internal void Place(LayoutBox child)
    {
        if (child.IsOutOfFlow)
        {
            child.StaticX = box.ContentX;
            child.StaticY = NextTop;
            // The box may come from a time when its parent was a flex container or a grid.
            (child.StaticAlignX, child.StaticAlignY) = (0f, 0f);
            return;
        }
        BoxResult result = boxes.Layout(child, new LayoutInput(space.Width, space.Height, space.Width, WidthMode.Fill));
        pending = pending.Join(result.TopMargin);
        float y = PlaceVertical(result);
        PlaceX(child, result);
        BoxAxis.Y.SetPosition(child, y);
    }

    /// <summary>Collapsing-through children join their bottom margin into the pending set without moving the flow edge.</summary>
    private float PlaceVertical(in BoxResult result)
    {
        if (result.CollapsesThrough)
        {
            float throughY = NextTop;
            pending = pending.Join(result.BottomMargin);
            return throughY;
        }
        float childY;
        if (atTop)
        {
            topMargin = pending;
            atTop = false;
            childY = box.ContentY;
        }
        else childY = bottom + pending.Sum;
        bottom = childY + BoxSizer.NonNegative(result.Height);
        pending = result.BottomMargin;
        if (result.FirstBaseline is { } first && float.IsFinite(first)) firstBaseline ??= childY + first;
        if (result.LastBaseline is { } last && float.IsFinite(last)) lastBaseline = childY + last;
        return childY;
    }

    /// <summary>Auto side margins absorb the free space, which centres a box whose both margins are auto.</summary>
    private void PlaceX(LayoutBox child, in BoxResult result)
    {
        float left = child.Margin.Left;
        float right = child.Margin.Right;
        float free = BoxSizer.Finite(space.Width - result.Width - left - right);
        bool leftAuto = BoxAxis.X.IsMarginStartAuto(child);
        bool rightAuto = BoxAxis.X.IsMarginEndAuto(child);
        if (leftAuto && rightAuto) left = right = Math.Max(0f, free) / 2f;
        else if (leftAuto) left = Math.Max(0f, free);
        else if (rightAuto) right = Math.Max(0f, free);
        BoxAxis.X.SetMargins(child, left, right);
        BoxAxis.X.SetPosition(child, box.ContentX + left);
    }

    /// <summary>Content height plus whichever margins still leave through the bottom edge.</summary>
    internal ContentResult Finish()
    {
        if (atTop)
        {
            return MarginCollapsing.PassBottom(box, space)
                ? new ContentResult(0f, TopMargin: pending, BottomMargin: pending, CollapsesThrough: true)
                : new ContentResult(0f, TopMargin: pending);
        }
        if (MarginCollapsing.PassBottom(box, space))
            return new ContentResult(BoxSizer.NonNegative(bottom - box.ContentY), firstBaseline, lastBaseline, topMargin, pending);
        return new ContentResult(BoxSizer.NonNegative(bottom + pending.Sum - box.ContentY), firstBaseline, lastBaseline, topMargin);
    }
}
