#nullable enable
using System;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses the background longhand comma lists.</summary>
internal static class BackgroundParser
{
    /// <summary>Parses a comma list of background images (url or gradient).</summary>
    public static bool TryParseImages(string text, in ValueContext context, out ImmutableArray<CssImage?> images)
    {
        images = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (text.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        ValueContext ctx = context;
        return CommaList.TryParse(text, (string part, out CssImage? image) =>
            CssImageParser.TryParse(part, ctx, out image) && image is not null, out images);
    }

    /// <summary>Parses a comma list of background sizes.</summary>
    public static bool TryParseSizes(string text, in ValueContext context, out ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> sizes)
    {
        ValueContext ctx = context;
        return CommaList.TryParse(text, (string part, out (BackgroundSizeMode Mode, Length X, Length Y) size) =>
            BackgroundSizeParser.TryParse(part, ctx, out size), out sizes);
    }

    /// <summary>Parses a comma list of background positions.</summary>
    public static bool TryParsePositions(string text, in ValueContext context, out ImmutableArray<(Length X, Length Y)> positions)
    {
        ValueContext ctx = context;
        return CommaList.TryParse(text, (string part, out (Length X, Length Y) position) =>
        {
            bool ok = PositionParser.TryParse(part, ctx, out Length x, out Length y);
            position = (x, y);
            return ok;
        }, out positions);
    }

    /// <summary>Parses a comma list of background repeats.</summary>
    public static bool TryParseRepeats(string text, out ImmutableArray<(BackgroundRepeat X, BackgroundRepeat Y)> repeats)
    {
        return CommaList.TryParse(text, (string part, out (BackgroundRepeat X, BackgroundRepeat Y) repeat) =>
            BackgroundRepeatParser.TryParse(part, out repeat), out repeats);
    }

    /// <summary>Parses the background shorthand; a trailing colour applies to the last layer only as CSS allows.</summary>
    public static bool TryParseShorthand(string text, in ValueContext context, out ImmutableArray<BackgroundLayer> layers, out Color4 color)
    {
        return BackgroundShorthandParser.TryParse(text, context, out layers, out color);
    }
}
