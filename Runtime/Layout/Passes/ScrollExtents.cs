#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Computes how far the content of every box reaches and keeps scroll positions inside that range; the transform of a child is ignored.</summary>
internal sealed class ScrollExtents
{
    /// <summary>Recomputes the scroll size of every box in the tree, bottom up, and clamps earlier scroll positions into the new range.</summary>
    public static void Apply(LayoutBox root)
    {
        if (root == null) return;
        Visit(root);
    }

    /// <summary>Bottom-up: returns in-flow reach plus absolute reach not yet taken by a containing block.</summary>
    private static (Reach InFlow, Reach Absolute) Visit(LayoutBox box)
    {
        var own = new Reach(BoxSizer.Finite(box.Width), BoxSizer.Finite(box.Height));
        var inFlow = Reach.None;
        var direct = Reach.None;
        var absolute = Reach.None;
        foreach (LayoutBox child in box.ChildList)
        {
            if (child.Kind == BoxKind.Text) continue;
            var reached = Visit(child);
            if (child.Style.Position == Position.Fixed) continue;
            float cx = BoxSizer.Finite(child.X);
            float cy = BoxSizer.Finite(child.Y);
            if (child.Style.Position == Position.Absolute)
                absolute = absolute.Union(reached.InFlow.Offset(cx, cy)).Union(reached.Absolute.Offset(cx, cy));
            else
            {
                inFlow = inFlow.Union(reached.InFlow.Offset(cx, cy));
                direct = direct.Union(new Reach(
                    cx + BoxSizer.Finite(child.Width) + BoxSizer.Finite(child.Margin.Right),
                    cy + BoxSizer.Finite(child.Height) + BoxSizer.Finite(child.Margin.Bottom)));
                absolute = absolute.Union(reached.Absolute.Offset(cx, cy));
            }
        }
        var lines = Reach.None;
        foreach (TextFragment fragment in box.FragmentList)
        {
            var at = new Reach(
                BoxSizer.Finite(fragment.X) + BoxSizer.Finite(fragment.Width),
                BoxSizer.Finite(fragment.Top) + BoxSizer.Finite(fragment.Height));
            lines = lines.Union(at);
        }
        direct = direct.Union(lines);
        bool takesAbsolute = ContainingBlockRules.ForAbsolute(box) || box.Parent == null;
        // As in browsers, the margins of the children and the padding of a box that scrolls belong to its content; what sticks out of a child gets neither.
        Reach padded = inFlow.Union(Clips(box) ? direct.Offset(BoxSizer.Finite(box.Padding.Right), BoxSizer.Finite(box.Padding.Bottom)) : lines);
        Reach content = takesAbsolute ? padded.Union(absolute) : padded;
        float paddingWidth = Math.Max(0f, BoxSizer.Finite(box.Width) - BoxSizer.Finite(box.Border.Left) - BoxSizer.Finite(box.Border.Right));
        float paddingHeight = Math.Max(0f, BoxSizer.Finite(box.Height) - BoxSizer.Finite(box.Border.Top) - BoxSizer.Finite(box.Border.Bottom));
        FinishScroll(box, content, paddingWidth, paddingHeight);
        Reach returned = Clips(box) ? own : own.Union(content);
        return (returned, takesAbsolute ? Reach.None : absolute);
    }

    /// <summary>Publishes ScrollWidth/Height from the content reach and keeps the scroll position in range.</summary>
    private static void FinishScroll(LayoutBox box, Reach content, float paddingWidth, float paddingHeight)
    {
        float borderLeft = BoxSizer.Finite(box.Border.Left);
        float borderTop = BoxSizer.Finite(box.Border.Top);
        box.ScrollWidth = Math.Max(0f, BoxSizer.Finite(content.IsEmpty ? paddingWidth : Math.Max(paddingWidth, content.Right - borderLeft)));
        if (content.IsEmpty) box.ScrollHeight = Math.Max(0f, BoxSizer.Finite(paddingHeight));
        else box.ScrollHeight = Math.Max(0f, BoxSizer.Finite(Math.Max(paddingHeight, content.Bottom - borderTop)));
        ApplyScrollPosition(box, paddingWidth, paddingHeight);
    }

    /// <summary>Visible overflow pins the position to 0; otherwise the previous box's position is clamped in.</summary>
    private static void ApplyScrollPosition(LayoutBox box, float paddingWidth, float paddingHeight)
    {
        ComputedStyle? style = box.Style;
        if (style.OverflowX == Overflow.Visible) box.ScrollX = 0f;
        if (style.OverflowY == Overflow.Visible) box.ScrollY = 0f;
        // The final height of an open list is not known yet, so TopLayerBox brings its position into range.
        if (box is { Kind: BoxKind.Picker, Element: { } select }) (box.ScrollX, box.ScrollY) = select.GetPickerBox() is { } old ? (old.ScrollX, old.ScrollY) : (0f, 0f);
        if (box.Kind != BoxKind.Element) return;
        var previous = box.Element?.GetBox() ?? box;
        if (style.OverflowX != Overflow.Visible)
            box.ScrollX = Math.Clamp(BoxSizer.Finite(previous.ScrollX), 0f, Math.Max(0f, box.ScrollWidth - paddingWidth));
        if (style.OverflowY != Overflow.Visible)
            box.ScrollY = Math.Clamp(BoxSizer.Finite(previous.ScrollY), 0f, Math.Max(0f, box.ScrollHeight - paddingHeight));
    }

    /// <summary>True when either axis clips, so descendants' overflow stays inside this box.</summary>
    private static bool Clips(LayoutBox box) =>
        box.Style.OverflowX != Overflow.Visible || box.Style.OverflowY != Overflow.Visible;

    /// <summary>The furthest right and bottom edge of a subtree, relative to the box that owns it.</summary>
    private readonly record struct Reach(float Right, float Bottom)
    {
        /// <summary>The empty reach (nothing reached).</summary>
        public static Reach None => new(float.MinValue, float.MinValue);

        /// <summary>True when nothing was reached.</summary>
        public bool IsEmpty => Right == float.MinValue && Bottom == float.MinValue;

        /// <summary>Component-wise maximum of two reaches.</summary>
        public Reach Union(Reach other) => new(Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

        /// <summary>Translates the reach; empty stays empty.</summary>
        public Reach Offset(float x, float y) => IsEmpty ? this : new(Right + x, Bottom + y);
    }
}
