#nullable enable
namespace HtmlUi.Css;

/// <summary>
/// Applies the CSS rules that fix up one computed value from the values of other properties of the
/// same element, after every longhand has been resolved. Runs once per element, never allocates.
/// </summary>
internal static class StyleAdjuster
{
    /// <summary>
    /// Fixes up <paramref name="style"/> in place. <paramref name="parent"/> being null marks the root
    /// element, whose display keeps <c>none</c> instead of being blockified.
    /// </summary>
    internal static void Apply(ComputedStyle style, ComputedStyle? parent)
    {
        AdjustBorderWidths(style);
        AdjustOutlineWidth(style);
        AdjustOverflow(style);
        Blockify(style, parent);
    }

    /// <summary>A side without a border style has zero used width, whatever width was specified.</summary>
    private static void AdjustBorderWidths(ComputedStyle style)
    {
        Edges<float> width = style.BorderWidth;
        Edges<BorderStyle> borderStyle = style.BorderStyle;
        if (borderStyle.Top == BorderStyle.None) width = width with { Top = 0f };
        if (borderStyle.Right == BorderStyle.None) width = width with { Right = 0f };
        if (borderStyle.Bottom == BorderStyle.None) width = width with { Bottom = 0f };
        if (borderStyle.Left == BorderStyle.None) width = width with { Left = 0f };
        style.BorderWidth = width;
    }

    /// <summary>Without an outline style the outline takes no space in paint either.</summary>
    private static void AdjustOutlineWidth(ComputedStyle style)
    {
        if (style.OutlineStyle == BorderStyle.None) style.OutlineWidth = 0f;
    }

    /// <summary>A lone <c>visible</c> overflow axis becomes <c>auto</c>, as CSS requires.</summary>
    private static void AdjustOverflow(ComputedStyle style)
    {
        bool xVisible = style.OverflowX == Overflow.Visible;
        bool yVisible = style.OverflowY == Overflow.Visible;
        if (xVisible == yVisible) return;
        if (xVisible) style.OverflowX = Overflow.Auto;
        else style.OverflowY = Overflow.Auto;
    }

    /// <summary>Flex and grid items, out-of-flow boxes and the root become block-level (inline → block, inline-flex → flex, inline-grid → grid).</summary>
    private static void Blockify(ComputedStyle style, ComputedStyle? parent)
    {
        bool isRoot = parent is null;
        bool blockify = isRoot
            || parent?.Display is Display.Flex or Display.InlineFlex or Display.Grid or Display.InlineGrid
            || style.Position is Position.Absolute or Position.Fixed;
        if (!blockify) return;

        style.Display = style.Display switch
        {
            Display.Inline or Display.InlineBlock => Display.Block,
            Display.InlineFlex => Display.Flex,
            Display.InlineGrid => Display.Grid,
            _ => style.Display,
        };
    }
}
