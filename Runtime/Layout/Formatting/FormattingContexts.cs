#nullable enable
using System.Collections.Frozen;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Knows which formatting context arranges the content of a box; a new kind of container is one entry.</summary>
internal static class FormattingContexts
{
    /// <summary>Shared stateless flex context.</summary>
    private static readonly FlexFormatting Flex = new();

    /// <summary>Shared stateless grid context.</summary>
    private static readonly GridFormatting Grid = new();

    /// <summary>Shared stateless inline context.</summary>
    private static readonly InlineFormatting Inline = new();

    /// <summary>Shared stateless block context.</summary>
    private static readonly BlockFormatting Block = new();

    /// <summary>Shared stateless table context.</summary>
    private static readonly TableFormatting Table = new();

    private static readonly FrozenDictionary<Display, IFormattingContext> ByDisplay = new Dictionary<Display, IFormattingContext>
    {
        [Display.Flex] = Flex,
        [Display.InlineFlex] = Flex,
        [Display.Grid] = Grid,
        [Display.InlineGrid] = Grid,
        [Display.Table] = Table,
        [Display.InlineTable] = Table,
    }.ToFrozenDictionary();

    /// <summary>Context for a box: by display first, then inline content, else block.</summary>
    public static IFormattingContext For(LayoutBox box)
        => ByDisplay.TryGetValue(box.Display, out var context) ? context : box.HasInlineContent ? Inline : Block;
}
