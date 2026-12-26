#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Whether vertical margins of a box's children may join the margins of the box itself.</summary>
internal static class MarginCollapsing
{
    /// <summary>True when the box forms a world of its own: no margin gets out through its edges.</summary>
    public static bool IsolatesMargins(LayoutBox box)
        => box.Parent == null || box.IsOutOfFlow || box.Display != Display.Block || box.Parent.IsFlexContainer
            || box.Style.OverflowX != Overflow.Visible || box.Style.OverflowY != Overflow.Visible;

    public static bool PassTop(LayoutBox box) => !IsolatesMargins(box) && box.Padding.Top + box.Border.Top == 0f;

    /// <summary>The height is automatic; BoxLayout holds the margin back when a minimum height separates it after all.</summary>
    public static bool PassBottom(LayoutBox box, in ContentSpace space)
        => !IsolatesMargins(box) && !space.HasHeight && box.Padding.Bottom + box.Border.Bottom == 0f;
}
