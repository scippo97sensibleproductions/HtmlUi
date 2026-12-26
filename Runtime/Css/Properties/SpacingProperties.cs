#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Margins, paddings and offsets.</summary>
internal static class SpacingProperties
{
    private static readonly LonghandHandler[] Margins = SideLonghands.Of<Length>(
        s => s.Margin, (s, v) => s.Margin = v,
        static (side, get, set) => new Longhand<Length>($"margin-{side}", get, set, Parse.LengthOrAuto)
        {
            Initial = "0", Affects = DirtyFlags.Layout, Syntax = "<length> | <percentage> | auto", Mix = Mix.Length,
            Description = $"Space outside the {side} border of the box; auto takes the free space on that side.", Example = $"margin-{side}: 8px",
        });

    private static readonly LonghandHandler[] Paddings = SideLonghands.Of<Length>(
        s => s.Padding, (s, v) => s.Padding = v,
        static (side, get, set) => new Longhand<Length>($"padding-{side}", get, set, Parse.PositiveLength)
        {
            Initial = "0", Affects = DirtyFlags.Layout, Syntax = "<length> | <percentage>", Mix = Mix.Length,
            Description = $"Space inside the {side} border, around the content.", Example = $"padding-{side}: 8px",
        });

    private static readonly LonghandHandler[] Insets = SideLonghands.Of<Length>(
        s => s.Inset, (s, v) => s.Inset = v,
        static (side, get, set) => new Longhand<Length>(side, get, set, Parse.LengthOrAuto)
        {
            Initial = "auto", Affects = DirtyFlags.Layout, Syntax = "<length> | <percentage> | auto", Mix = Mix.Length,
            Description = $"Distance from the containing block to the {side} edge of a positioned box.", Example = $"{side}: 10px",
        });

    /// <summary>Margin, padding and inset longhands plus their side and logical shorthands.</summary>
    public static PropertyHandler[] All { get; } =
    [
        .. Margins, .. Paddings, .. Insets,
        new SidesShorthand("margin", Margins[0], Margins[1], Margins[2], Margins[3])
        {
            Syntax = "<margin-top> <margin-right>? <margin-bottom>? <margin-left>?",
            Description = "Space outside the border on all four sides.", Example = "margin: 8px 16px",
        },
        new SidesShorthand("padding", Paddings[0], Paddings[1], Paddings[2], Paddings[3])
        {
            Syntax = "<padding-top> <padding-right>? <padding-bottom>? <padding-left>?",
            Description = "Space inside the border on all four sides.", Example = "padding: 8px 16px",
        },
        new SidesShorthand("inset", Insets[0], Insets[1], Insets[2], Insets[3])
        {
            Syntax = "<top> <right>? <bottom>? <left>?",
            Description = "Distances from the containing block on all four sides.", Example = "inset: 0 10px",
        },
        new PairShorthand("margin-inline", Margins[3], Margins[1])
        {
            Syntax = "<margin-left> <margin-right>?",
            Description = "Left and right space outside the border.", Example = "margin-inline: auto",
        },
        new PairShorthand("margin-block", Margins[0], Margins[2])
        {
            Syntax = "<margin-top> <margin-bottom>?",
            Description = "Top and bottom space outside the border.", Example = "margin-block: 8px",
        },
        new PairShorthand("padding-inline", Paddings[3], Paddings[1])
        {
            Syntax = "<padding-left> <padding-right>?",
            Description = "Left and right space inside the border.", Example = "padding-inline: 16px",
        },
        new PairShorthand("padding-block", Paddings[0], Paddings[2])
        {
            Syntax = "<padding-top> <padding-bottom>?",
            Description = "Top and bottom space inside the border.", Example = "padding-block: 8px",
        },
        new PairShorthand("inset-inline", Insets[3], Insets[1])
        {
            Syntax = "<left> <right>?",
            Description = "Distances to the left and right edges of the containing block.", Example = "inset-inline: 10px",
        },
        new PairShorthand("inset-block", Insets[0], Insets[2])
        {
            Syntax = "<top> <bottom>?",
            Description = "Distances to the top and bottom edges of the containing block.", Example = "inset-block: 10px",
        },
    ];
}
