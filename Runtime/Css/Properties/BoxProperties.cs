#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Display, position, size and stacking behaviour.</summary>
internal static class BoxProperties
{
    private const int MaxContentTokens = 64;
    private static readonly Keywords<Display> Displays = new(
        ("none", Display.None), ("block", Display.Block), ("inline", Display.Inline), ("inline-block", Display.InlineBlock),
        ("flex", Display.Flex), ("inline-flex", Display.InlineFlex),
        ("grid", Display.Grid), ("inline-grid", Display.InlineGrid),
        ("table", Display.Table), ("inline-table", Display.InlineTable),
        ("table-row-group", Display.TableRowGroup), ("table-header-group", Display.TableHeaderGroup), ("table-footer-group", Display.TableFooterGroup),
        ("table-row", Display.TableRow), ("table-cell", Display.TableCell), ("table-caption", Display.TableCaption));

    private static readonly Keywords<Position> Positions = new(
        ("static", Position.Static), ("relative", Position.Relative), ("absolute", Position.Absolute), ("fixed", Position.Fixed), ("sticky", Position.Sticky));

    private static readonly Keywords<BoxSizing> Sizings = new(
        ("content-box", BoxSizing.ContentBox), ("border-box", BoxSizing.BorderBox));

    private static readonly Keywords<Overflow> Overflows = new(
        ("visible", Overflow.Visible), ("hidden", Overflow.Hidden), ("auto", Overflow.Auto), ("scroll", Overflow.Scroll), ("clip", Overflow.Hidden));

    private static readonly Keywords<bool> PointerHits = new(("auto", true), ("none", false));

    private static readonly LonghandHandler DisplayProperty = new Longhand<Display>("display", s => s.Display, (s, v) => s.Display = v, Displays.TryParse)
    {
        Initial = "inline", Affects = DirtyKind.Structure, Syntax = Displays.Syntax,
        Description = "Whether and how the box takes part in layout; none removes it and its children entirely.", Example = "display: block",
    };

    private static readonly LonghandHandler PositionProperty = new Longhand<Position>("position", s => s.Position, (s, v) => s.Position = v, Positions.TryParse)
    {
        Initial = "static", Affects = DirtyKind.Layout, Syntax = Positions.Syntax,
        Description = "Whether the normal flow decides the place of the box, or the offsets in top, right, bottom and left do.", Example = "position: relative",
    };

    private static readonly LonghandHandler BoxSizingProperty = new Longhand<BoxSizing>("box-sizing", s => s.BoxSizing, (s, v) => s.BoxSizing = v, Sizings.TryParse)
    {
        Initial = "content-box", Affects = DirtyKind.Layout, Syntax = Sizings.Syntax,
        Description = "Whether width and height cover only the content, or the padding and border as well.", Example = "box-sizing: border-box",
    };

    private static readonly LonghandHandler OverflowX = new Longhand<Overflow>("overflow-x", s => s.OverflowX, (s, v) => s.OverflowX = v, Overflows.TryParse)
    {
        Initial = "visible", Affects = DirtyKind.Layout, Syntax = Overflows.Syntax,
        Description = "What happens when content sticks out of the box on the left and right.", Example = "overflow-x: hidden",
    };

    private static readonly LonghandHandler OverflowY = new Longhand<Overflow>("overflow-y", s => s.OverflowY, (s, v) => s.OverflowY = v, Overflows.TryParse)
    {
        Initial = "visible", Affects = DirtyKind.Layout, Syntax = Overflows.Syntax,
        Description = "What happens when content sticks out of the box above and below.", Example = "overflow-y: hidden",
    };

    private static readonly LonghandHandler Width = new Longhand<Length>("width", s => s.Width, (s, v) => s.Width = v, Parse.Size)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <length> | <percentage> | min-content | max-content | fit-content", Mix = Mix.Length,
        Description = "The width of the box; auto fills the available space, fit-content only takes what the content needs.", Example = "width: 200px",
    };

    private static readonly LonghandHandler Height = new Longhand<Length>("height", s => s.Height, (s, v) => s.Height = v, Parse.Size)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <length> | <percentage> | min-content | max-content | fit-content", Mix = Mix.Length,
        Description = "The height of the box; auto and the words for content sizes all fit the content.", Example = "height: 100px",
    };

    private static readonly LonghandHandler MinWidth = new Longhand<Length>("min-width", s => s.MinWidth, (s, v) => s.MinWidth = v, Parse.PositiveLengthOrAuto)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <length> | <percentage>", Mix = Mix.Length,
        Description = "The smallest width the box may take; the content may overflow when auto is smaller.", Example = "min-width: 50px",
    };

    private static readonly LonghandHandler MinHeight = new Longhand<Length>("min-height", s => s.MinHeight, (s, v) => s.MinHeight = v, Parse.PositiveLengthOrAuto)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <length> | <percentage>", Mix = Mix.Length,
        Description = "The smallest height the box may take; the content may overflow when auto is smaller.", Example = "min-height: 50px",
    };

    private static readonly LonghandHandler MaxWidth = new Longhand<Length>("max-width", s => s.MaxWidth, (s, v) => s.MaxWidth = v, Parse.PositiveLengthOrNone)
    {
        Initial = "none", Affects = DirtyKind.Layout, Syntax = "none | <length> | <percentage>", Mix = Mix.Length,
        Description = "The largest width the box may take, or none for no limit.", Example = "max-width: 500px",
    };

    private static readonly LonghandHandler MaxHeight = new Longhand<Length>("max-height", s => s.MaxHeight, (s, v) => s.MaxHeight = v, Parse.PositiveLengthOrNone)
    {
        Initial = "none", Affects = DirtyKind.Layout, Syntax = "none | <length> | <percentage>", Mix = Mix.Length,
        Description = "The largest height the box may take, or none for no limit.", Example = "max-height: 500px",
    };

    private static readonly LonghandHandler AspectRatio = new Longhand<float?>("aspect-ratio", s => s.AspectRatio, (s, v) => s.AspectRatio = v, TryAspectRatio)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <number> | <number> / <number>",
        Description = "Keeps the height and width in this relation when only one of them is set; auto uses the natural size.", Example = "aspect-ratio: 16 / 9",
    };

    private static readonly LonghandHandler ZIndex = new Longhand<int?>("z-index", s => s.ZIndex, (s, v) => s.ZIndex = v, TryZIndex)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <integer>",
        Description = "The stacking order of a positioned box among its siblings; auto keeps the document order.", Example = "z-index: 5",
    };

    private static readonly LonghandHandler Opacity = new Longhand<float>("opacity", s => s.Opacity, (s, v) => s.Opacity = v, TryOpacity)
    {
        Initial = "1", Affects = DirtyKind.Paint, Syntax = "<number> | <percentage>", Mix = ClampOpacity,
        Description = "How opaque the element and its children are painted, from 0 (invisible) to 1.", Example = "opacity: 0.5",
    };

    private static readonly LonghandHandler PointerEvents = new Longhand<bool>("pointer-events", s => s.PointerEvents, (s, v) => s.PointerEvents = v, PointerHits.TryParse)
    {
        Initial = "auto", Affects = DirtyKind.Paint, Syntax = PointerHits.Syntax, Inherited = true,
        Description = "Whether pointer events can hit this element; none lets them pass through to what is behind it.", Example = "pointer-events: none",
    };

    private static readonly LonghandHandler Content = new Longhand<string?>("content", s => s.Content, (s, v) => s.Content = v, TryContent)
    {
        Initial = "normal", Affects = DirtyKind.Structure, Syntax = "normal | none | <string>+",
        Description = "The text a pseudo-element shows before or after its element; normal and none add nothing.", Example = "content: \"hi\"",
    };

    /// <summary>All box-model longhands plus the <c>overflow</c> shorthand.</summary>
    public static PropertyHandler[] All { get; } =
    [
        DisplayProperty, PositionProperty, BoxSizingProperty, OverflowX, OverflowY, Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight,
        AspectRatio, ZIndex, Opacity, PointerEvents, Content,
        new PairShorthand("overflow", OverflowX, OverflowY)
        {
            Syntax = "<overflow-x> <overflow-y>?",
            Description = "What happens when content sticks out of the box, horizontally and vertically.", Example = "overflow: hidden auto",
        },
    ];

    /// <summary>A number or percentage, clamped to 0..1 as CSS requires.</summary>
    private static bool TryOpacity(string text, in ValueContext context, out float value)
    {
        bool ok = Parse.Fraction(text, context, out value);
        value = ok ? Math.Clamp(value, 0f, 1f) : 0f;
        return ok;
    }

    private static float ClampOpacity(float a, float b, float t) => Math.Clamp(Mix.Float(a, b, t), 0f, 1f);

    /// <summary><c>auto</c>, a single ratio, or <c>w / h</c>; null stands for <c>auto</c>.</summary>
    private static bool TryAspectRatio(string text, in ValueContext context, out float? value)
    {
        value = null;
        if (Parse.IsKeyword(text, "auto")) return true;
        if (!TopLevelSplit.TryTokensWithSlash(text, out string[] parts)) return false;
        if (parts.Length == 1) return TryRatio(parts[0], out value);
        if (parts.Length == 3 && parts[1] == "/")
            return TryPositiveRatioPart(parts[0], out float w) && TryPositiveRatioPart(parts[2], out float h) && TrySetRatio(w / h, out value);
        return false;
    }

    /// <summary>One positive number as the whole ratio.</summary>
    private static bool TryRatio(string text, out float? value)
    {
        value = null;
        return TryPositiveRatioPart(text, out float ratio) && TrySetRatio(ratio, out value);
    }

    private static bool TryPositiveRatioPart(string text, out float value) => Parse.PositiveNumber(text, default, out value) && value > 0f;

    /// <summary>Accepts only a finite positive ratio.</summary>
    private static bool TrySetRatio(float ratio, out float? value)
    {
        value = float.IsFinite(ratio) && ratio > 0f ? ratio : null;
        return value.HasValue;
    }

    /// <summary><c>auto</c> (null) or an integer.</summary>
    private static bool TryZIndex(string text, in ValueContext context, out int? value)
    {
        value = null;
        if (Parse.IsKeyword(text, "auto")) return true;
        if (!Parse.Integer(text, context, out int parsed)) return false;
        value = parsed;
        return true;
    }

    /// <summary><c>normal</c>/<c>none</c> (null) or one or more quoted strings concatenated.</summary>
    private static bool TryContent(string text, in ValueContext context, out string? value)
    {
        value = null;
        if (Parse.IsKeyword(text, "normal") || Parse.IsKeyword(text, "none")) return true;
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length == 0 || tokens.Length > MaxContentTokens) return false;
        // A known unsupported form is refused, never silently dropped (architecture: nothing fails silently).
        string joined = "";
        for (int i = 0; i < tokens.Length; i++)
        {
            if (!ValueTokenizer.TryUnquote(tokens[i], out string part)) return false;
            joined += part;
        }
        value = joined;
        return true;
    }
}
