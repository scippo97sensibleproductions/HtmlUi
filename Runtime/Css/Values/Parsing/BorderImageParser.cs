#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Reads the values of the border-image properties and of their shorthand.</summary>
internal static class BorderImageParser
{
    /// <summary>The keywords of border-image-repeat.</summary>
    internal static readonly Keywords<BorderImageRepeat> Repeats = new(("stretch", BorderImageRepeat.Stretch), ("repeat", BorderImageRepeat.Repeat),
        ("round", BorderImageRepeat.Round), ("space", BorderImageRepeat.Space));

    /// <summary>One to four numbers or percentages, with <c>fill</c> before or after them.</summary>
    public static bool TryParseSlice(string text, in ValueContext context, out (Edges<Length> Sides, bool IsFilled) slice)
    {
        slice = default;
        string[] tokens = TopLevelSplit.Tokens(text);
        bool isFirst = tokens.Length > 0 && IsFill(tokens[0]), isLast = tokens.Length > 1 && IsFill(tokens[^1]);
        if (isFirst && isLast) return false;
        if (isFirst) tokens = tokens[1..];
        else if (isLast) tokens = tokens[..^1];
        if (!TryParseSides<Length>(tokens, context, TryParseCut, out var sides)) return false;
        slice = (sides, isFirst || isLast);
        return true;
    }

    /// <summary>One to four sizes: a multiple of the border width, a length, a percentage or auto.</summary>
    public static bool TryParseWidth(string text, in ValueContext context, out Edges<BorderImageLength> width)
        => TryParseSides(TopLevelSplit.Tokens(text), context, TryParseThickness, out width);

    /// <summary>One to four distances: a multiple of the border width or a length.</summary>
    public static bool TryParseOutset(string text, in ValueContext context, out Edges<BorderImageLength> outset)
        => TryParseSides(TopLevelSplit.Tokens(text), context, TryParseDistance, out outset);

    /// <summary>One keyword for both directions, or one for the width and one for the height.</summary>
    public static bool TryParseRepeat(string text, in ValueContext context, out (BorderImageRepeat X, BorderImageRepeat Y) repeat)
    {
        repeat = default;
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length is 0 or > 2 || !Repeats.TryParse(tokens[0], context, out var x) || !Repeats.TryParse(tokens[^1], context, out var y)) return false;
        repeat = (x, y);
        return true;
    }

    /// <summary>The shorthand: source, slice [/ width [/ outset]] and repeat in any order, each at most once.</summary>
    public static bool TryParseShorthand(string text, in ValueContext context, out BorderImage image)
    {
        image = BorderImage.Initial;
        if (!TopLevelSplit.TryTokensWithSlash(text, out string[] tokens) || tokens.Length == 0) return false;
        bool hasSource = false, hasSlice = false, hasRepeat = false;
        int at = 0;
        while (at < tokens.Length)
        {
            string token = tokens[at];
            if (!hasSource && CssImageParser.TryParse(token, context, out var source))
            {
                hasSource = true;
                image = image with { Source = source };
                at++;
            }
            else if (!hasRepeat && Repeats.TryParse(token, context, out _))
            {
                hasRepeat = true;
                string run = Run(tokens, ref at, static (string t, in ValueContext c) => Repeats.TryParse(t, c, out _), context);
                if (!TryParseRepeat(run, context, out var repeat)) return false;
                image = image with { RepeatX = repeat.X, RepeatY = repeat.Y };
            }
            else if (!hasSlice && IsSlice(token, context))
            {
                hasSlice = true;
                if (!TryParseSizes(tokens, ref at, context, ref image)) return false;
            }
            else return false;
        }
        return true;
    }

    /// <summary>Slice [/ width [/ outset]]; the width may be left out between two slashes.</summary>
    private static bool TryParseSizes(string[] tokens, ref int at, in ValueContext context, ref BorderImage image)
    {
        if (!TryParseSlice(Run(tokens, ref at, IsSlice, context), context, out var slice)) return false;
        image = image with { Slice = slice.Sides, IsFilled = slice.IsFilled };
        if (!SkipSlash(tokens, ref at)) return true;
        string widths = Run(tokens, ref at, static (string t, in ValueContext c) => TryParseThickness(t, c, out _), context);
        if (widths.Length > 0)
        {
            if (!TryParseWidth(widths, context, out var width)) return false;
            image = image with { Width = width };
        }
        if (!SkipSlash(tokens, ref at)) return widths.Length > 0;
        if (!TryParseOutset(Run(tokens, ref at, static (string t, in ValueContext c) => TryParseDistance(t, c, out _), context), context, out var outset)) return false;
        image = image with { Outset = outset };
        return true;
    }

    /// <summary>Tells whether a token belongs to the part being read.</summary>
    private delegate bool TokenTest(string token, in ValueContext context);

    /// <summary>The tokens from here on that pass the test, as one text.</summary>
    private static string Run(string[] tokens, ref int at, TokenTest belongs, in ValueContext context)
    {
        int start = at;
        while (at < tokens.Length && belongs(tokens[at], context)) at++;
        return string.Join(' ', tokens[start..at]);
    }

    private static bool SkipSlash(string[] tokens, ref int at)
    {
        if (at >= tokens.Length || tokens[at] != "/") return false;
        at++;
        return true;
    }

    private static bool IsFill(string token) => Parse.IsKeyword(token, "fill");

    private static bool IsSlice(string token, in ValueContext context) => IsFill(token) || TryParseCut(token, context, out _);

    /// <summary>One to four values; missing ones mirror the opposite side.</summary>
    private static bool TryParseSides<T>(string[] tokens, in ValueContext context, ValueParser<T> parse, out Edges<T> sides) where T : struct
    {
        sides = default;
        if (tokens.Length is 0 or > 4) return false;
        Span<T> values = [default, default, default, default];
        for (int i = 0; i < tokens.Length; i++)
            if (!parse(tokens[i], context, out values[i])) return false;
        T right = tokens.Length > 1 ? values[1] : values[0];
        sides = new Edges<T>(values[0], right, tokens.Length > 2 ? values[2] : values[0], tokens.Length > 3 ? values[3] : right);
        return true;
    }

    /// <summary>A number of picture pixels or a percentage. Lengths such as 10px are not allowed, as in browsers.</summary>
    private static bool TryParseCut(string text, in ValueContext context, out Length cut)
    {
        bool isPercent = text.EndsWith('%');
        bool isRead = Parse.PositiveNumber(isPercent ? text[..^1] : text, context, out float value);
        cut = isPercent ? Length.FromPercent(value) : Length.FromPx(value);
        return isRead;
    }

    private static bool TryParseThickness(string text, in ValueContext context, out BorderImageLength value)
        => TryParseMultiple(text, context, out value, out bool isRead) ? isRead : TryWrap(Parse.PositiveLengthOrAuto(text, context, out var length), length, out value);

    private static bool TryParseDistance(string text, in ValueContext context, out BorderImageLength value)
        => TryParseMultiple(text, context, out value, out bool isRead) ? isRead
            : TryWrap(Parse.PositiveLength(text, context, out var length) && length.Percent == 0f && !text.EndsWith('%'), length, out value);

    /// <summary>True when the text is a plain number; it is only valid when it is not negative.</summary>
    private static bool TryParseMultiple(string text, in ValueContext context, out BorderImageLength value, out bool isValid)
    {
        bool isNumber = Parse.Number(text, context, out float factor);
        isValid = isNumber && factor >= 0f;
        value = BorderImageLength.Times(factor);
        return isNumber;
    }

    private static bool TryWrap(bool isRead, Length length, out BorderImageLength value)
    {
        value = new BorderImageLength(0f, length);
        return isRead;
    }
}
