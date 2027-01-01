#nullable enable
using System;
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Font, text and colour; first in the table, because em and currentColor depend on them.</summary>
internal static class TextProperties
{
    /// <summary><c>normal</c> (false), <c>italic</c>/<c>oblique</c> (true).</summary>
    private static bool TryParseFontStyle(string text, in ValueContext context, out bool value)
    {
        string word = text.Trim();
        value = word.Equals("italic", StringComparison.OrdinalIgnoreCase) || word.Equals("oblique", StringComparison.OrdinalIgnoreCase);
        return word.Equals("normal", StringComparison.OrdinalIgnoreCase) || value;
    }

    /// <summary><c>normal</c> (false) or a keyword list containing <c>tabular-nums</c> (true); other numeric keywords are accepted and ignored.</summary>
    private static bool TryParseTabularNums(string text, in ValueContext context, out bool value)
    {
        value = false;
        string[] words = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return false;
        foreach (string word in words)
        {
            string w = HtmlTags.ToLowerAscii(word);
            if (w is "normal" or "ordinal" or "slashed-zero" or "lining-nums" or "proportional-nums" or "oldstyle-nums" or "diagonal-fractions" or "stacked-fractions")
            {
                if (w == "proportional-nums") value = false;
                continue;
            }
            if (w != "tabular-nums") return false;
            value = true;
        }
        return true;
    }

    /// <summary><c>normal</c> (0) or a finite pixel length; percentages are refused here.</summary>
    private static bool TryParseSpacing(string text, in ValueContext context, out float value)
    {
        if (Parse.IsKeyword(text, "normal")) { value = 0f; return true; }
        return Parse.Pixels(text, context, out value) && float.IsFinite(value);
    }

    /// <summary><c>normal</c>/<c>bold</c> or a number 1..1000.</summary>
    private static bool TryParseFontWeight(string text, in ValueContext context, out int value) => FontWeightParser.TryParse(text, out value);

    /// <summary>Comma-separated family names, quoted or bare.</summary>
    private static bool TryParseFamily(string text, in ValueContext context, out ImmutableArray<string> value) => FontFamilyParser.TryParse(text, out value);

    private static readonly Keywords<TextAlign> Aligns = new(
        ("left", TextAlign.Left), ("right", TextAlign.Right), ("center", TextAlign.Center),
        ("justify", TextAlign.Justify), ("start", TextAlign.Left), ("end", TextAlign.Right));

    private static readonly Keywords<WhiteSpace> WhiteSpaces = new(
        ("normal", WhiteSpace.Normal), ("nowrap", WhiteSpace.NoWrap), ("pre", WhiteSpace.Pre),
        ("pre-wrap", WhiteSpace.PreWrap), ("pre-line", WhiteSpace.PreLine));

    private static readonly Keywords<TextTransform> Transforms = new(
        ("none", TextTransform.None), ("uppercase", TextTransform.Uppercase),
        ("lowercase", TextTransform.Lowercase), ("capitalize", TextTransform.Capitalize));

    private static readonly Keywords<TextOverflow> Overflows = new(
        ("clip", TextOverflow.Clip), ("ellipsis", TextOverflow.Ellipsis));

    private static readonly Keywords<VerticalAlign> VerticalAligns = new(
        ("baseline", VerticalAlign.Baseline), ("top", VerticalAlign.Top),
        ("middle", VerticalAlign.Middle), ("bottom", VerticalAlign.Bottom));

    private static readonly Keywords<Visibility> Visibilities = new(
        ("visible", Visibility.Visible), ("hidden", Visibility.Hidden));

    /// <summary>Text shadows (never inset).</summary>
    private static bool TryParseTextShadow(string text, in ValueContext context, out ImmutableArray<Shadow> value)
        => ShadowParser.TryParse(text, context, false, out value);

    /// <summary>One keyword word; <c>auto</c> becomes null (the normal cursor).</summary>
    private static bool TryParseCursor(string text, in ValueContext context, out string? value)
    {
        string trimmed = text.Trim();
        if (trimmed.Length == 0) { value = null; return false; }
        foreach (char c in trimmed)
            if (!(char.IsLetter(c) || c == '-' || c == '_')) { value = null; return false; }
        value = Parse.IsKeyword(trimmed, "auto") ? null : HtmlTags.ToLowerAscii(trimmed);
        return true;
    }

    private static bool TryParseDecorationLine(string text, in ValueContext context, out (bool Underline, bool LineThrough) value)
    {
        value = (false, false);
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length == 0) return false;
        bool noneSeen = false;
        foreach (string token in tokens)
        {
            if (token.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                if (noneSeen || tokens.Length != 1) return false;
                noneSeen = true;
            }
            else if (token.Equals("underline", StringComparison.OrdinalIgnoreCase))
            {
                if (value.Underline) return false;
                value.Underline = true;
            }
            else if (token.Equals("line-through", StringComparison.OrdinalIgnoreCase))
            {
                if (value.LineThrough) return false;
                value.LineThrough = true;
            }
            else return false;
        }
        return !noneSeen || tokens.Length == 1;
    }

    private static readonly LonghandHandler FontSize = new Longhand<float>("font-size", s => s.FontSize, (s, v) => s.FontSize = v, FontSizeParser.TryParse)
    {
        Inherited = true, Initial = "medium", Affects = DirtyKind.Layout, Syntax = "<length> | <percentage> | xx-small | x-small | small | medium | large | x-large | xx-large | smaller | larger",
        Mix = Mix.PositiveFloat, IsRelativeToParent = true,
        Description = "The size of the text glyphs, in the same unit as the other lengths.", Example = "font-size: 20px",
    };

    private static readonly LonghandHandler Color = new Longhand<Color4>("color", s => s.Color, (s, v) => s.Color = v, Parse.Color)
    {
        Inherited = true, Initial = "black", Affects = DirtyKind.Paint, Syntax = "<color>", Mix = Mix.Color, IsRelativeToParent = true,
        Description = "The colour text and inline content are drawn in.", Example = "color: red",
    };

    private static readonly LonghandHandler FontFamily = new Longhand<ImmutableArray<string>>("font-family", s => s.FontFamily, (s, v) => s.FontFamily = v, TryParseFamily)
    {
        Inherited = true, Initial = "sans-serif", Affects = DirtyKind.Layout, Syntax = "<family-name>#", Comparer = new ListComparer<string>((a, b) => string.Equals(a, b, StringComparison.Ordinal)),
        Description = "The fonts tried in order until one can draw the text.", Example = "font-family: Arial, sans-serif",
    };

    private static readonly LonghandHandler FontWeight = new Longhand<int>("font-weight", s => s.FontWeight, (s, v) => s.FontWeight = v, TryParseFontWeight)
    {
        Inherited = true, Initial = "400", Affects = DirtyKind.Layout, Syntax = "normal | bold | <number>", Mix = Mix.Int,
        Description = "How thick the strokes of the text are; bigger numbers are heavier.", Example = "font-weight: 700",
    };

    private static readonly LonghandHandler FontStyle = new Longhand<bool>("font-style", s => s.Italic, (s, v) => s.Italic = v, TryParseFontStyle)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = "normal | italic | oblique",
        Description = "Whether slanted letterforms are used for the text.", Example = "font-style: italic",
    };

    private static readonly LonghandHandler FontVariantNumeric = new Longhand<bool>("font-variant-numeric", s => s.TabularNums, (s, v) => s.TabularNums = v, TryParseTabularNums)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = "normal | tabular-nums",
        Description = "Whether digits all take the same width, so timers and counters do not jitter.", Example = "font-variant-numeric: tabular-nums",
    };

    private static readonly LonghandHandler LineHeight = new Longhand<LineHeight>("line-height", s => s.SpecifiedLineHeight, (s, v) => s.SpecifiedLineHeight = v,
        (string text, in ValueContext ctx, out LineHeight v) => LineHeightParser.TryParse(text, ctx, ctx.FontSize, out v))
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = "normal | <number> | <length> | <percentage>",
        Description = "The height of each line of text, as a multiple of the font size or a length.", Example = "line-height: 1.5",
    };

    private static readonly LonghandHandler LetterSpacing = new Longhand<float>("letter-spacing", s => s.LetterSpacing, (s, v) => s.LetterSpacing = v, TryParseSpacing)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = "normal | <length>", Mix = Mix.Float,
        Description = "Extra space added after every character.", Example = "letter-spacing: 2px",
    };

    private static readonly LonghandHandler WordSpacing = new Longhand<float>("word-spacing", s => s.WordSpacing, (s, v) => s.WordSpacing = v, TryParseSpacing)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = "normal | <length>", Mix = Mix.Float,
        Description = "Extra space added after every word.", Example = "word-spacing: 4px",
    };

    private static readonly Keywords<Direction> Directions = new(("ltr", Direction.Ltr), ("rtl", Direction.Rtl));

    private static readonly LonghandHandler DirectionProperty = new Longhand<Direction>("direction", s => s.Direction, (s, v) => s.Direction = v, Directions.TryParse)
    {
        Inherited = true, Initial = "ltr", Affects = DirtyKind.Layout, Syntax = Directions.Syntax,
        Description = "Reading direction: rtl runs the flex/grid main axis and text from the right.", Example = "direction: rtl",
    };

    private static readonly LonghandHandler TextAlignProperty = new Longhand<TextAlign>("text-align", s => s.TextAlign, (s, v) => s.TextAlign = v, Aligns.TryParse)
    {
        Inherited = true, Initial = "left", Affects = DirtyKind.Layout, Syntax = Aligns.Syntax,
        Description = "Where each line of text sits inside its block.", Example = "text-align: center",
    };

    private static readonly LonghandHandler WhiteSpaceProperty = new Longhand<WhiteSpace>("white-space", s => s.WhiteSpace, (s, v) => s.WhiteSpace = v, WhiteSpaces.TryParse)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = WhiteSpaces.Syntax,
        Description = "Whether spaces and line breaks in the source are kept and where lines may wrap.", Example = "white-space: pre-wrap",
    };

    private static readonly Keywords<OverflowWrap> OverflowWraps = new(
        ("normal", OverflowWrap.Normal), ("break-word", OverflowWrap.BreakWord), ("anywhere", OverflowWrap.Anywhere));

    private static readonly Keywords<WordBreak> WordBreaks = new(
        ("normal", WordBreak.Normal), ("break-all", WordBreak.BreakAll), ("keep-all", WordBreak.KeepAll));

    private static readonly LonghandHandler OverflowWrapProperty = new Longhand<OverflowWrap>("overflow-wrap", s => s.OverflowWrap, (s, v) => s.OverflowWrap = v, OverflowWraps.TryParse)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = OverflowWraps.Syntax,
        Description = "Whether a word longer than the line may be broken to fit.", Example = "overflow-wrap: break-word",
    };

    private static readonly LonghandHandler WordBreakProperty = new Longhand<WordBreak>("word-break", s => s.WordBreak, (s, v) => s.WordBreak = v, WordBreaks.TryParse)
    {
        Inherited = true, Initial = "normal", Affects = DirtyKind.Layout, Syntax = WordBreaks.Syntax,
        Description = "Whether words may break anywhere, only after hyphens, or not at all.", Example = "word-break: break-all",
    };

    private static readonly LonghandHandler TextTransformProperty = new Longhand<TextTransform>("text-transform", s => s.TextTransform, (s, v) => s.TextTransform = v, Transforms.TryParse)
    {
        Inherited = true, Initial = "none", Affects = DirtyKind.Layout, Syntax = Transforms.Syntax,
        Description = "Whether the case of the text is changed before it is drawn.", Example = "text-transform: uppercase",
    };

    private static readonly LonghandHandler TextShadow = new Longhand<ImmutableArray<Shadow>>("text-shadow", s => s.TextShadows, (s, v) => s.TextShadows = v, TryParseTextShadow)
    {
        Inherited = true, Initial = "none", Affects = DirtyKind.Paint, Syntax = "none | <shadow> [, <shadow>]*", Mix = ShadowMix.Mix, Comparer = new ListComparer<Shadow>(static (a, b) => a == b),
        Description = "Shadows drawn behind the text. The third length blurs a shadow; without an offset that makes the text glow.", Example = "text-shadow: 0 0 12px #4cf",
    };

    private static readonly LonghandHandler VisibilityProperty = new Longhand<Visibility>("visibility", s => s.Visibility, (s, v) => s.Visibility = v, Visibilities.TryParse)
    {
        Inherited = true, Initial = "visible", Affects = DirtyKind.Paint, Syntax = Visibilities.Syntax,
        Description = "Whether the box is drawn; hidden boxes still take space.", Example = "visibility: hidden",
    };

    private static readonly LonghandHandler Cursor = new Longhand<string?>("cursor", s => s.Cursor, (s, v) => s.Cursor = v, TryParseCursor)
    {
        Inherited = true, Initial = "auto", Affects = DirtyKind.Paint, Syntax = "<cursor-keyword>",
        Description = "The shape of the pointer over this box. The page only reports the word in UiPage.Cursor; the game picks the picture.", Example = "cursor: pointer",
    };

    private static readonly LonghandHandler TextOverflowProperty = new Longhand<TextOverflow>("text-overflow", s => s.TextOverflow, (s, v) => s.TextOverflow = v, Overflows.TryParse)
    {
        Initial = "clip", Affects = DirtyKind.Layout, Syntax = Overflows.Syntax,
        Description = "How text that does not fit ends, cut off or with an ellipsis.", Example = "text-overflow: ellipsis",
    };

    private static readonly LonghandHandler VerticalAlignProperty = new Longhand<VerticalAlign>("vertical-align", s => s.VerticalAlign, (s, v) => s.VerticalAlign = v, VerticalAligns.TryParse)
    {
        Initial = "baseline", Affects = DirtyKind.Layout, Syntax = VerticalAligns.Syntax,
        Description = "Where an inline box sits relative to its neighbours on the line.", Example = "vertical-align: middle",
    };

    private static readonly LonghandHandler TextDecorationLine = new Longhand<(bool Underline, bool LineThrough)>("text-decoration-line",
        s => (s.Underline, s.LineThrough), (s, v) => { s.Underline = v.Underline; s.LineThrough = v.LineThrough; }, TryParseDecorationLine)
    {
        Initial = "none", Affects = DirtyKind.Paint, Syntax = "none | underline | line-through | underline line-through",
        Description = "Lines drawn through or under the text.", Example = "text-decoration-line: underline",
    };

    /// <summary>All text/font longhands plus the font and text-decoration shorthands.</summary>
    public static PropertyHandler[] All { get; } =
    [
        FontSize, Color, FontFamily, FontWeight, FontStyle, FontVariantNumeric, LineHeight, LetterSpacing, WordSpacing, TextAlignProperty, WhiteSpaceProperty,
        DirectionProperty, TextTransformProperty, OverflowWrapProperty, WordBreakProperty, TextShadow, VisibilityProperty, Cursor, TextOverflowProperty, VerticalAlignProperty, TextDecorationLine,
        new CustomShorthand("font", TryApplyFont, FontFamily, FontSize, FontWeight, FontStyle, LineHeight)
        {
            IsRelativeToParent = true, Syntax = "[ <font-style> || <font-weight> ]? <font-size> [ / <line-height> ]? <font-family>",
            Description = "Style, weight, size, line height and family in one.", Example = "font: italic bold 16px/1.5 Arial, sans-serif",
        },
        new CustomShorthand("text-decoration", TryApplyTextDecoration, TextDecorationLine)
        {
            Syntax = "<text-decoration-line> solid? currentcolor?",
            Description = "What lines are drawn through or under the text.", Example = "text-decoration: underline solid",
        },
    ];

    /// <summary>The <c>font</c> shorthand: style/weight are optional, size and family are not.</summary>
    private static bool TryApplyFont(ComputedStyle target, string value, in ValueContext context)
    {
        if (!FontShorthandParser.TryParse(value, context, out float size, out LineHeight lineHeight, out int weight, out bool italic, out ImmutableArray<string> families)) return false;
        target.FontFamily = families;
        target.FontSize = size;
        target.FontWeight = weight;
        target.Italic = italic;
        target.SpecifiedLineHeight = lineHeight;
        return true;
    }

    /// <summary>The <c>text-decoration</c> shorthand: the line words plus optional <c>solid</c>/<c>currentcolor</c>.</summary>
    private static bool TryApplyTextDecoration(ComputedStyle target, string value, in ValueContext context)
    {
        string[] tokens = TopLevelSplit.Tokens(value);
        if (tokens.Length == 0) return false;
        bool solidSeen = false;
        bool colorSeen = false;
        var lineTokens = new System.Collections.Generic.List<string>();
        foreach (string token in tokens)
        {
            if (token.Equals("solid", StringComparison.OrdinalIgnoreCase))
            {
                if (solidSeen) return false;
                solidSeen = true;
                continue;
            }
            if (token.Equals("currentcolor", StringComparison.OrdinalIgnoreCase))
            {
                if (colorSeen) return false;
                colorSeen = true;
                continue;
            }
            lineTokens.Add(token);
        }
        if (lineTokens.Count == 0)
        {
            (target.Underline, target.LineThrough) = (false, false);
            return true;
        }
        return TryParseDecorationLine(string.Join(" ", lineTokens), context, out var decoration)
            && ApplyDecoration(target, decoration);
    }

    private static bool ApplyDecoration(ComputedStyle target, (bool Underline, bool LineThrough) decoration)
    {
        (target.Underline, target.LineThrough) = decoration;
        return true;
    }

    // Cursor keywords are ASCII; fold A-Z by hand so the stored word never depends on the locale (CA1308).
}
