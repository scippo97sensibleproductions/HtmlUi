#nullable enable
using HtmlUi.Dom;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Transforms of a box.</summary>
internal static class TransformProperties
{
    private static readonly LonghandHandler Transform = new Longhand<ImmutableArray<TransformFunction>>("transform", s => s.Transform, (s, v) => s.Transform = v, TransformParser.TryParse)
    {
        Comparer = new ListComparer<TransformFunction>(Equals),
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <transform-list>", Mix = TransformMix.Blend,
        Description = "Moves, turns or warps the box without changing where layout puts it.", Example = "transform: translate(8px, 16px) rotate(45deg)",
    };

    private static readonly LonghandHandler Translate = new Longhand<(Length, Length)>("translate", s => (s.TranslateX, s.TranslateY), (s, v) => (s.TranslateX, s.TranslateY) = v, TryParseTranslate)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <length-percentage> <length-percentage>?", Mix = (a, b, t) => (Mix.Length(a.Item1, b.Item1, t), Mix.Length(a.Item2, b.Item2, t)),
        Description = "Shifts the box by the given amount along each axis.", Example = "translate: 8px 16px",
    };

    private static readonly LonghandHandler Rotate = new Longhand<float>("rotate", s => s.Rotate, (s, v) => s.Rotate = v, TryParseRotate)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <angle>", Mix = Mix.Float,
        Description = "Turns the box by the given angle around its origin.", Example = "rotate: 45deg",
    };

    private static readonly LonghandHandler Scale = new Longhand<(float, float)>("scale", s => (s.ScaleX, s.ScaleY), (s, v) => (s.ScaleX, s.ScaleY) = v, TryParseScale)
    {
        Initial = "none", Affects = DirtyFlags.Paint, Syntax = "none | <number-percentage>{1,2}", Mix = (a, b, t) => (Mix.Float(a.Item1, b.Item1, t), Mix.Float(a.Item2, b.Item2, t)),
        Description = "Stretches or shrinks the box along each axis.", Example = "scale: 2 0.5",
    };

    private static readonly LonghandHandler TransformOrigin = new Longhand<(Length, Length)>("transform-origin", s => (s.TransformOriginX, s.TransformOriginY), (s, v) => (s.TransformOriginX, s.TransformOriginY) = v, TryParseOrigin)
    {
        Initial = "50% 50%", Affects = DirtyFlags.Paint, Syntax = "<length-percentage>{1,2} | left | center | right | top | bottom", Mix = (a, b, t) => (Mix.Length(a.Item1, b.Item1, t), Mix.Length(a.Item2, b.Item2, t)),
        Description = "The point inside the box at which a transform turns or stretches it, like a pin through paper.", Example = "transform-origin: 0 0",
    };

    /// <summary>The five transform longhands.</summary>
    public static PropertyHandler[] All { get; } = [Transform, Translate, Rotate, Scale, TransformOrigin];

    /// <summary><c>none</c> or one/two lengths (x, then y defaulting to 0).</summary>
    private static bool TryParseTranslate(string text, in ValueContext context, out (Length, Length) value)
    {
        value = (Length.Zero, Length.Zero);
        if (Parse.IsKeyword(text, "none")) return true;
        string[] parts = TopLevelSplit.Tokens(text);
        if (parts.Length is < 1 or > 2) return false;
        if (!LengthParser.TryParse(parts[0], context, LengthKeywords.Nothing, true, out Length x) || x.Kind != LengthKind.Value) return false;
        Length y = Length.Zero;
        if (parts.Length == 2)
        {
            if (!LengthParser.TryParse(parts[1], context, LengthKeywords.Nothing, true, out y) || y.Kind != LengthKind.Value) return false;
        }
        value = (x, y);
        return true;
    }

    /// <summary><c>none</c> or one angle in degrees.</summary>
    private static bool TryParseRotate(string text, in ValueContext context, out float value)
    {
        value = 0f;
        if (Parse.IsKeyword(text, "none")) return true;
        string[] parts = TopLevelSplit.Tokens(text);
        if (parts.Length != 1) return false;
        return LengthParser.TryParseAngle(parts[0], out value);
    }

    private static bool TryParseScale(string text, in ValueContext context, out (float, float) value)
    {
        value = (1f, 1f);
        if (Parse.IsKeyword(text, "none")) return true;
        string[] parts = TopLevelSplit.Tokens(text);
        if (parts.Length is < 1 or > 2) return false;
        if (!Parse.Fraction(parts[0], context, out float x)) return false;
        float y = x;
        if (parts.Length == 2 && !Parse.Fraction(parts[1], context, out y)) return false;
        value = (x, y);
        return true;
    }

    private static bool TryParseOrigin(string text, in ValueContext context, out (Length, Length) value)
    {
        value = (Length.FromPercent(50f), Length.FromPercent(50f));
        string[] parts = TopLevelSplit.Tokens(text);
        if (parts.Length is < 1 or > 2) return false;
        if (!PositionParser.TryParse(parts, context, out Length x, out Length y)) return false;
        value = (x, y);
        return true;
    }
}
