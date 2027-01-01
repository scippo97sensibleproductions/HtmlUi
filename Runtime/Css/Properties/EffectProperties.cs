#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Masks, box shadows and how images fit their box.</summary>
internal static class EffectProperties
{
    private static readonly Keywords<ObjectFit> Fits = new(
        ("fill", ObjectFit.Fill), ("contain", ObjectFit.Contain), ("cover", ObjectFit.Cover), ("none", ObjectFit.None));

    private static readonly ListComparer<MaskLayer> MasksComparer = new((a, b) => Equals(a.Image, b.Image));
    private static readonly ListComparer<Shadow> ShadowsComparer = new(static (a, b) => a == b);
    private static readonly ListComparer<ClipPathPoint> ClipPathComparer = new(static (a, b) => a.Equals(b));

    private static readonly LonghandHandler MaskImage = new Longhand<ImmutableArray<MaskLayer>>("mask-image",
        s => s.Masks, (s, v) => s.Masks = v, TryParseMaskImages)
    {
        Comparer = MasksComparer,
        Initial = "none", Affects = DirtyKind.Paint, Syntax = "none | <gradient>",
        Description = "One gradient that lets the background show where it is opaque and hides it where it is transparent. Pictures cannot be masks.", Example = "mask-image: linear-gradient(black, transparent)",
    };

    private static readonly LonghandHandler ClipPath = new Longhand<ClipPathValue>("clip-path",
        s => s.ClipPath, (s, v) => s.ClipPath = v, TryParseClipPath)
    {
        Comparer = ClipPathValueComparer.Instance,
        Initial = "none", Affects = DirtyKind.Paint, Syntax = "none | polygon(...) | circle(<length-percentage> [at <position>]) | ellipse(<length-percentage> <length-percentage> [at <position>]) | inset(<length-percentage>{1,4})",
        Description = "Cuts the element and everything inside it to a shape; percentages use the border box.", Example = "clip-path: circle(40% at 50% 50%)",
    };

    private static readonly LonghandHandler BoxShadow = new Longhand<ImmutableArray<Shadow>>("box-shadow",
        s => s.BoxShadows, (s, v) => s.BoxShadows = v, TryParseBoxShadows)
    {
        Comparer = ShadowsComparer,
        Initial = "none", Affects = DirtyKind.Paint, Syntax = "none | <shadow>[, <shadow>]*", Mix = ShadowMix.Mix,
        Description = "Soft shadows cast by the box border, drawn outside or inside the box.", Example = "box-shadow: 4px 8px 2px red",
    };

    private sealed class FiltersComparer : IEqualityComparer<CssFilters>
    {
        public static readonly FiltersComparer Instance = new();

        public bool Equals(CssFilters? x, CssFilters? y) => CssFilters.Equal(x, y);

        public int GetHashCode(CssFilters obj) => obj.Hash;
    }

    private static readonly LonghandHandler FilterHandler = new Longhand<CssFilters>("filter",
        s => s.Filter, (s, v) => s.Filter = v, TryParseFilters)
    {
        Comparer = FiltersComparer.Instance,
        Initial = "none", Affects = DirtyKind.Paint,
        Syntax = "none | brightness(<number-percentage>) | contrast(<number-percentage>) | grayscale(<number-percentage>) | saturate(<number-percentage>) | invert(<number-percentage>) | opacity(<number-percentage>) | sepia(<number-percentage>) | blur(<length>)",
        Description = "Recolours the whole rendered box (and blurs it) as one picture, like a photo filter.", Example = "filter: grayscale(1) brightness(1.2)",
    };

    private static readonly LonghandHandler ObjectFitHandler = new Longhand<ObjectFit>("object-fit",
        s => s.ObjectFit, (s, v) => s.ObjectFit = v, Fits.TryParse)
    {
        Initial = "fill", Affects = DirtyKind.Paint, Syntax = Fits.Syntax,
        Description = "How an image is squeezed or cropped to fill its box.", Example = "object-fit: cover",
    };

    private static readonly LonghandHandler ImageRendering = new Longhand<bool>("image-rendering",
        s => s.ImagePixelated, (s, v) => s.ImagePixelated = v, TryParseImageRendering)
    {
        Inherited = true,
        Initial = "auto", Affects = DirtyKind.Paint, Syntax = "auto | pixelated | crisp-edges",
        Description = "Whether scaled images keep sharp square pixels or are smoothed.", Example = "image-rendering: pixelated",
    };

    /// <summary>Mask, clip-path, box-shadow, object-fit, image-rendering and the mask shorthands (including -webkit-).</summary>
    public static PropertyHandler[] All { get; } =
    [
        MaskImage, ClipPath, BoxShadow, FilterHandler, ObjectFitHandler, ImageRendering,
        new CustomShorthand("mask", TryApplyMask, MaskImage)
        {
            Syntax = "none | <gradient>",
            Description = "The same as mask-image.",
            Example = "mask: linear-gradient(black, transparent)",
        },
        new CustomShorthand("-webkit-mask-image", TryApplyMask, MaskImage)
        {
            Syntax = "none | <gradient>",
            Description = "The same as mask-image.",
            Example = "-webkit-mask-image: linear-gradient(black, transparent)",
        },
        new CustomShorthand("-webkit-mask", TryApplyMask, MaskImage)
        {
            Syntax = "none | <gradient>",
            Description = "The same as mask-image.",
            Example = "-webkit-mask: linear-gradient(black, transparent)",
        },
    ];

    /// <summary><c>none</c> or a list of filter functions.</summary>
    private static bool TryParseFilters(string text, in ValueContext context, out CssFilters value)
        => FilterParser.TryParse(text, context, out value);

    /// <summary><c>none</c> or a <c>polygon()</c> with at least three points; other shapes are refused so the diagnostic names <c>polygon()</c>.</summary>
    private static bool TryParseClipPath(string text, in ValueContext context, out ClipPathValue value)
    {
        if (ClipPathParser.TryParse(text, context, out value)) return true;
        value = ClipPathValue.None;
        return false;
    }

    /// <summary>Point-wise equality of two clip paths (the points are records, so <see cref="ClipPathPoint"/> equality is by value).</summary>
    private sealed class ClipPathValueComparer : IEqualityComparer<ClipPathValue>
    {
        public static readonly ClipPathValueComparer Instance = new();

        public bool Equals(ClipPathValue? x, ClipPathValue? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            if (x.ShapeKind != y.ShapeKind || x.Center != y.Center) return false;
            if (x.ShapeKind != 0) return x.ShapeLengths.Equals(y.ShapeLengths);
            if (x.Points.IsDefaultOrEmpty || y.Points.IsDefaultOrEmpty) return x.Points.IsDefaultOrEmpty && y.Points.IsDefaultOrEmpty;
            return ClipPathComparer.Equals(x.Points, y.Points);
        }

        public int GetHashCode(ClipPathValue obj)
        {
            if (obj.ShapeKind != 0)
            {
                unchecked
                {
                    int hash = obj.ShapeKind * 31 + obj.Center.GetHashCode();
                    foreach (var length in obj.ShapeLengths) hash = hash * 31 + length.GetHashCode();
                    return hash;
                }
            }
            if (obj.Points.IsDefaultOrEmpty) return 0;
            unchecked
            {
                int hash = 17;
                foreach (var p in obj.Points) hash = hash * 31 + p.GetHashCode();
                return hash;
            }
        }
    }

    /// <summary><c>none</c> or exactly one gradient; pictures and several masks are refused (CSS014 territory).</summary>
    private static bool TryParseMaskImages(string text, in ValueContext context, out ImmutableArray<MaskLayer> masks)
    {
        masks = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (text.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        if (!BackgroundParser.TryParseImages(text, context, out ImmutableArray<CssImage?> images)) return false;
        // Refused here, so that the author gets a message instead of a page without its mask.
        if (images is not [GradientImage gradient]) return false;
        masks = [new MaskLayer { Image = gradient }];
        return true;
    }

    /// <summary>Comma list of box shadows (<c>none</c> gives an empty list).</summary>
    private static bool TryParseBoxShadows(string text, in ValueContext context, out ImmutableArray<Shadow> shadows)
    {
        if (ShadowParser.TryParse(text, context, true, out shadows)) return true;
        shadows = [];
        return false;
    }

    /// <summary><c>auto</c> (smooth) or <c>pixelated</c>/<c>crisp-edges</c> (sharp square pixels).</summary>
    private static bool TryParseImageRendering(string text, in ValueContext context, out bool pixelated)
    {
        string t = text.Trim();
        if (t.Equals("auto", StringComparison.OrdinalIgnoreCase)) { pixelated = false; return true; }
        if (t.Equals("pixelated", StringComparison.OrdinalIgnoreCase)
            || t.Equals("crisp-edges", StringComparison.OrdinalIgnoreCase)) { pixelated = true; return true; }
        pixelated = false;
        return false;
    }

    /// <summary>Shared body of mask-image and its shorthands.</summary>
    private static bool TryApplyMask(ComputedStyle target, string value, in ValueContext context)
    {
        if (!TryParseMaskImages(value, context, out ImmutableArray<MaskLayer> masks)) return false;
        target.Masks = masks;
        return true;
    }
}
