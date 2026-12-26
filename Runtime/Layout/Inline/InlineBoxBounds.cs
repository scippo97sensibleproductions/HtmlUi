#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Collects the area every inline box covers over all lines, then turns all positions into parent-relative ones.</summary>
internal sealed class InlineBoxBounds
{
    private readonly Dictionary<LayoutBox, InlineArea> areas = [];

    /// <summary>Grows the area of an inline box, in coordinates of the container's border box.</summary>
    public void Include(LayoutBox box, float left, float top, float right, float bottom)
    {
        var area = new InlineArea(BoxSizer.Finite(left), BoxSizer.Finite(top), BoxSizer.Finite(right), BoxSizer.Finite(bottom));
        areas[box] = areas.TryGetValue(box, out var known) ? known.Union(area) : area;
    }

    /// <summary>What a box covers so far; null when it is on no line.</summary>
    public InlineArea? AreaOf(LayoutBox box) => areas.TryGetValue(box, out var area) ? area : null;

    /// <summary>Sets X, Y, Width, Height of the inline boxes and makes everything inside them relative to them.</summary>
    public void Apply(LayoutBox container) => Apply(container, 0f, 0f);

    /// <summary>Rebases children of one parent into parent-relative coordinates, recursing into inline boxes.</summary>
    private void Apply(LayoutBox parent, float originX, float originY)
    {
        foreach (var child in parent.ChildList)
        {
            if (child.IsOutOfFlow)
            {
                child.StaticX -= originX;
                child.StaticY -= originY;
            }
            else if (child.Kind == BoxKind.Text || child.IsLineBreak) SetArea(child, default, 0f, 0f);
            else if (child.Display == Display.Inline && child.Replaced == null) ApplyInline(child, originX, originY);
            else
            {
                child.FlowX -= originX;
                child.FlowY -= originY;
            }
        }
    }

    /// <summary>Sets an inline box from its covered area and rebases its contents and fragments.</summary>
    private void ApplyInline(LayoutBox box, float originX, float originY)
    {
        if (AreaOf(box) is not { } area)
        {
            // It keeps the origin of its parent, for the out-of-flow boxes it may still hold.
            SetArea(box, default, 0f, 0f);
            Apply(box, originX, originY);
            return;
        }
        SetArea(box, area, originX, originY);
        foreach (var fragment in box.FragmentList)
        {
            fragment.X -= area.Left;
            fragment.Top -= area.Top;
            fragment.BaselineY -= area.Top;
        }
        Apply(box, area.Left, area.Top);
    }

    /// <summary>Writes a box's position/size from an area relative to an origin.</summary>
    private static void SetArea(LayoutBox box, in InlineArea area, float originX, float originY)
    {
        (box.X, box.Y) = (area.Left - originX, area.Top - originY);
        (box.Width, box.Height) = (area.Right - area.Left, area.Bottom - area.Top);
    }
}
