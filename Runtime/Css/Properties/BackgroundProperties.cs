#nullable enable
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Background colour, images, sizes, positions and repeats.</summary>
internal static class BackgroundProperties
{
    /// <summary>Image-list equality by record value.</summary>
    private static readonly ListComparer<CssImage?> ImagesComparer = new(Equals);
    private static readonly ListComparer<(BackgroundSizeMode Mode, Length X, Length Y)> SizesComparer = new((a, b) => a.Equals(b));
    private static readonly ListComparer<(Length X, Length Y)> PositionsComparer = new((a, b) => a.Equals(b));
    private static readonly ListComparer<(BackgroundRepeat X, BackgroundRepeat Y)> RepeatsComparer = new((a, b) => a.Equals(b));

    private static readonly LonghandHandler Color = new Longhand<Color4>("background-color", s => s.BackgroundColor, (s, v) => s.BackgroundColor = v, Parse.Color)
    {
        Initial = "transparent", Affects = DirtyFlags.Paint, Syntax = "<color>", Mix = Mix.Color,
        Description = "The colour painted behind the background images.", Example = "background-color: red",
    };

    private static readonly LonghandHandler Images = new Longhand<ImmutableArray<CssImage?>>("background-image",
        s => s.BackgroundLists.Images,
        (s, v) => { s.BackgroundLists = s.BackgroundLists with { Images = v.Length == 0 ? [null] : v }; },
        TryParseImages)
    {
        Comparer = ImagesComparer,
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <image>[, <image>]*", Mix = MixImages,
        Description = "The pictures or gradients painted in the background, first on top.", Example = "background-image: url(pic.png)",
    };

    private static readonly LonghandHandler Sizes = new Longhand<ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)>>("background-size",
        s => s.BackgroundLists.Sizes,
        (s, v) => { s.BackgroundLists = s.BackgroundLists with { Sizes = v }; },
        TryParseSizes)
    {
        Comparer = SizesComparer,
        Initial = "auto", Affects = DirtyFlags.Paint, Syntax = "auto | cover | contain | <length-percentage> [<length-percentage>]?[, <size>]*", Mix = MixSizes,
        Description = "How big each background image is drawn.", Example = "background-size: 200px 100px",
    };

    private static readonly LonghandHandler Positions = new Longhand<ImmutableArray<(Length X, Length Y)>>("background-position",
        s => s.BackgroundLists.Positions,
        (s, v) => { s.BackgroundLists = s.BackgroundLists with { Positions = v }; },
        TryParsePositions)
    {
        Comparer = PositionsComparer,
        Initial = "0% 0%", Affects = DirtyFlags.Paint, Syntax = "<position>[, <position>]*", Mix = MixPositions,
        Description = "Where each background image starts inside the box.", Example = "background-position: 20px 10px",
    };

    private static readonly LonghandHandler Repeats = new Longhand<ImmutableArray<(BackgroundRepeat X, BackgroundRepeat Y)>>("background-repeat",
        s => s.BackgroundLists.Repeats,
        (s, v) => { s.BackgroundLists = s.BackgroundLists with { Repeats = v }; },
        TryParseRepeats)
    {
        Comparer = RepeatsComparer,
        Initial = "repeat", Affects = DirtyFlags.Paint, Syntax = "repeat | no-repeat | repeat-x | repeat-y | <repeat-style>{1,2}[, <repeat-style>{1,2}]*",
        Description = "Whether each background image tiles across the box or is drawn once.", Example = "background-repeat: no-repeat",
    };

    /// <summary>All background longhands, the <c>background</c> shorthand, and the effect properties.</summary>
    public static PropertyHandler[] All { get; } =
    [
        Color, Images, Sizes, Positions, Repeats,
        new CustomShorthand("background", TryApplyBackground, Color, Images, Sizes, Positions, Repeats)
        {
            Syntax = "<bg-layer>[, <bg-layer>]*",
            Description = "Colour, image, size, position and repeat in one declaration; parts left out go back to their start values.",
            Example = "background: url(pic.png) no-repeat 20px 10px / 200px 100px red",
        },
        .. EffectProperties.All,
    ];

    /// <summary>Image list parser; failures leave an empty list for the caller to reject.</summary>
    private static bool TryParseImages(string text, in ValueContext context, out ImmutableArray<CssImage?> images)
    {
        if (BackgroundParser.TryParseImages(text, context, out images)) return true;
        images = [];
        return false;
    }

    /// <summary>Size list parser.</summary>
    private static bool TryParseSizes(string text, in ValueContext context, out ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> sizes)
    {
        if (BackgroundParser.TryParseSizes(text, context, out sizes)) return true;
        sizes = [];
        return false;
    }

    /// <summary>Position list parser.</summary>
    private static bool TryParsePositions(string text, in ValueContext context, out ImmutableArray<(Length X, Length Y)> positions)
    {
        if (BackgroundParser.TryParsePositions(text, context, out positions)) return true;
        positions = [];
        return false;
    }

    /// <summary>Repeat list parser.</summary>
    private static bool TryParseRepeats(string text, in ValueContext context, out ImmutableArray<(BackgroundRepeat X, BackgroundRepeat Y)> repeats)
    {
        if (BackgroundParser.TryParseRepeats(text, out repeats)) return true;
        repeats = [];
        return false;
    }

    /// <summary>The <c>background</c> shorthand: parts left out reset to their initial values.</summary>
    private static bool TryApplyBackground(ComputedStyle target, string value, in ValueContext context)
    {
        if (!BackgroundParser.TryParseShorthand(value, context, out ImmutableArray<BackgroundLayer> layers, out Color4 color)) return false;
        target.BackgroundColor = color;
        target.BackgroundLists = BackgroundLists.FromLayers(layers);
        return true;
    }

    /// <summary>Images cannot blend into each other, so equal lists stay and the rest switches halfway.</summary>
    private static ImmutableArray<CssImage?> MixImages(ImmutableArray<CssImage?> a, ImmutableArray<CssImage?> b, float t)
    {
        if (a.Length != b.Length) return t < 0.5f ? a : b;
        for (int i = 0; i < a.Length; i++)
            if (!Equals(a[i], b[i])) return t < 0.5f ? a : b;
        return a;
    }

    private static ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> MixSizes(
        ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> a,
        ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> b, float t)
    {
        if (a.Length != b.Length) return t < 0.5f ? a : b;
        var result = new (BackgroundSizeMode Mode, Length X, Length Y)[a.Length];
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].Mode != BackgroundSizeMode.Explicit || b[i].Mode != BackgroundSizeMode.Explicit)
                return t < 0.5f ? a : b;
            result[i] = (a[i].Mode, Mix.Length(a[i].X, b[i].X, t), Mix.Length(a[i].Y, b[i].Y, t));
        }
        return ImmutableArray.Create(result);
    }

    private static ImmutableArray<(Length X, Length Y)> MixPositions(
        ImmutableArray<(Length X, Length Y)> a, ImmutableArray<(Length X, Length Y)> b, float t)
    {
        if (a.Length != b.Length) return t < 0.5f ? a : b;
        var result = new (Length X, Length Y)[a.Length];
        for (int i = 0; i < a.Length; i++)
            result[i] = (Mix.Length(a[i].X, b[i].X, t), Mix.Length(a[i].Y, b[i].Y, t));
        return ImmutableArray.Create(result);
    }
}
