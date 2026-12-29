#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A picture in place of the border, cut into nine slices so that it fits a box of any size.</summary>
internal static class BorderImageProperties
{
    private static readonly LonghandHandler Source = new Longhand<CssImage?>("border-image-source",
        s => s.BorderImage.Source, (s, v) => s.BorderImage = s.BorderImage with { Source = v }, CssImageParser.TryParse)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <image>",
        Description = "The picture or gradient drawn instead of the border; it takes no space of its own.", Example = "border-image-source: url(frame.png)",
    };

    private static readonly LonghandHandler Slice = new Longhand<(Edges<Length> Sides, bool IsFilled)>("border-image-slice",
        s => (s.BorderImage.Slice, s.BorderImage.IsFilled), (s, v) => s.BorderImage = s.BorderImage with { Slice = v.Sides, IsFilled = v.IsFilled },
        BorderImageParser.TryParseSlice)
    {
        Initial = "100%", Affects = DirtyFlags.Paint, Syntax = "[<number> | <percentage>]{1,4} && fill?", Mix = MixSlice,
        Description = "Where the picture is cut, in its own pixels (a number without px) or percent; fill also draws the middle.", Example = "border-image-slice: 24 fill",
    };

    private static readonly LonghandHandler Width = new Longhand<Edges<BorderImageLength>>("border-image-width",
        s => s.BorderImage.Width, (s, v) => s.BorderImage = s.BorderImage with { Width = v }, BorderImageParser.TryParseWidth)
    {
        Initial = "1", Affects = DirtyFlags.Paint, Syntax = "[<number> | <length> | <percentage> | auto]{1,4}", Mix = MixSides,
        Description = "How thick the picture is drawn; a number is a multiple of the border width, auto the size of the slice.", Example = "border-image-width: 24px",
    };

    private static readonly LonghandHandler Outset = new Longhand<Edges<BorderImageLength>>("border-image-outset",
        s => s.BorderImage.Outset, (s, v) => s.BorderImage = s.BorderImage with { Outset = v }, BorderImageParser.TryParseOutset)
    {
        Initial = "0", Affects = DirtyFlags.Paint, Syntax = "[<number> | <length>]{1,4}", Mix = MixSides,
        Description = "How far the picture reaches outside the box; a number is a multiple of the border width.", Example = "border-image-outset: 6px",
    };

    private static readonly LonghandHandler Repeat = new Longhand<(BorderImageRepeat X, BorderImageRepeat Y)>("border-image-repeat",
        s => (s.BorderImage.RepeatX, s.BorderImage.RepeatY), (s, v) => s.BorderImage = s.BorderImage with { RepeatX = v.X, RepeatY = v.Y },
        BorderImageParser.TryParseRepeat)
    {
        Initial = "stretch", Affects = DirtyFlags.Paint, Syntax = "[stretch | repeat | round | space]{1,2}",
        Description = "Whether the sides and the middle are stretched or tiled; round only shows whole tiles.", Example = "border-image-repeat: round",
    };

    /// <summary>What <c>border-image</c> sets, and <c>border</c> sets back.</summary>
    public static LonghandHandler[] Longhands { get; } = [Source, Slice, Width, Outset, Repeat];

    /// <summary>The longhands and their shorthand.</summary>
    public static PropertyHandler[] All { get; } =
    [
        .. Longhands,
        new CustomShorthand("border-image", TryApply, Longhands)
        {
            Syntax = "<source> || <slice> [/ <width>? [/ <outset>]?]? || <repeat>",
            Description = "A picture cut into nine slices in place of the border. Write it after border, which removes it.",
            Example = "border-image: url(frame.png) 24 fill / 24px round",
        },
    ];

    private static bool TryApply(ComputedStyle target, string value, in ValueContext context)
    {
        if (!BorderImageParser.TryParseShorthand(value, context, out var image)) return false;
        target.BorderImage = image;
        return true;
    }

    private static (Edges<Length> Sides, bool IsFilled) MixSlice((Edges<Length> Sides, bool IsFilled) a, (Edges<Length> Sides, bool IsFilled) b, float t)
        => a.IsFilled == b.IsFilled ? (MixEdges(a.Sides, b.Sides, t, static (x, y, t) => NotNegative(Mix.Length(x, y, t))), a.IsFilled) : t < 0.5f ? a : b;

    private static Edges<BorderImageLength> MixSides(Edges<BorderImageLength> a, Edges<BorderImageLength> b, float t) => MixEdges(a, b, t, static (x, y, t) =>
        x.Length.IsAuto || y.Length.IsAuto ? t < 0.5f ? x : y
            : new BorderImageLength(Mix.PositiveFloat(x.Factor, y.Factor, t), Mix.Length(x.Length, y.Length, t)));

    private static Edges<T> MixEdges<T>(Edges<T> a, Edges<T> b, float t, Func<T, T, float, T> mix)
        => new(mix(a.Top, b.Top, t), mix(a.Right, b.Right, t), mix(a.Bottom, b.Bottom, t), mix(a.Left, b.Left, t));

    private static Length NotNegative(Length value) => new(value.Kind, MathF.Max(value.Px, 0f), MathF.Max(value.Percent, 0f));
}
