#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Parses the transform function list into its functions.</summary>
internal static class TransformParser
{
    /// <summary>Parses a transform value; "none" yields an empty array.</summary>
    public static bool TryParse(string text, in ValueContext context, out ImmutableArray<TransformFunction> functions)
    {
        functions = [];
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim();
        if (t.Equals("none", StringComparison.OrdinalIgnoreCase)) return true;
        string[] tokens = TopLevelSplit.Tokens(t);
        if (tokens.Length == 0) return false;
        var list = new List<TransformFunction>();
        foreach (string token in tokens)
        {
            if (!TryParseOne(token, context, out TransformFunction? fn)) return false;
            list.Add(fn);
        }
        functions = [.. list];
        return true;
    }

    private static bool TryParseOne(string token, in ValueContext context, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (!ValueTokenizer.TryGetFunctionArgs(token, out string name, out string args)) return false;
        // Arguments separate on commas only; a space-separated argument is not valid CSS here.
        if (!TopLevelSplit.TrySplit(args, ',', out string[] parts)) return false;
        return name switch
        {
            "translate" => TryTranslate(parts, context, out function),
            "translatex" => TryTranslateAxis(parts, context, true, out function),
            "translatey" => TryTranslateAxis(parts, context, false, out function),
            "scale" => TryScale(parts, out function),
            "scalex" => TryScaleAxis(parts, true, out function),
            "scaley" => TryScaleAxis(parts, false, out function),
            "rotate" => TryRotate(parts, out function),
            "skewx" => TrySkewAxis(parts, true, out function),
            "skewy" => TrySkewAxis(parts, false, out function),
            "skew" => TrySkew(parts, out function),
            "matrix" => TryMatrix(parts, out function),
            _ => false,
        };
    }

    private static bool TryTranslate(string[] parts, in ValueContext context, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length is < 1 or > 2) return false;
        if (!TryLength(parts[0], context, out Length x)) return false;
        Length y = Length.Zero;
        if (parts.Length == 2 && !TryLength(parts[1], context, out y)) return false;
        function = new TranslateFunction(x, y);
        return true;
    }

    private static bool TryTranslateAxis(string[] parts, in ValueContext context, bool horizontal, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length != 1 || !TryLength(parts[0], context, out Length value)) return false;
        function = horizontal ? new TranslateFunction(value, Length.Zero) : new TranslateFunction(Length.Zero, value);
        return true;
    }

    private static bool TryScale(string[] parts, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length is < 1 or > 2) return false;
        if (!LengthParser.TryParseNumber(parts[0], out float a)) return false;
        float b = a;
        if (parts.Length == 2 && !LengthParser.TryParseNumber(parts[1], out b)) return false;
        function = new ScaleFunction(a, b);
        return true;
    }

    private static bool TryScaleAxis(string[] parts, bool horizontal, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length != 1 || !LengthParser.TryParseNumber(parts[0], out float value)) return false;
        function = horizontal ? new ScaleFunction(value, 1f) : new ScaleFunction(1f, value);
        return true;
    }

    private static bool TryRotate(string[] parts, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length != 1 || !LengthParser.TryParseAngle(parts[0], out float degrees)) return false;
        function = new RotateFunction(degrees);
        return true;
    }

    private static bool TrySkewAxis(string[] parts, bool horizontal, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length != 1 || !LengthParser.TryParseAngle(parts[0], out float degrees)) return false;
        function = horizontal ? new SkewFunction(degrees, 0f) : new SkewFunction(0f, degrees);
        return true;
    }

    private static bool TrySkew(string[] parts, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length is < 1 or > 2) return false;
        if (!LengthParser.TryParseAngle(parts[0], out float ax)) return false;
        float ay = 0f;
        if (parts.Length == 2 && !LengthParser.TryParseAngle(parts[1], out ay)) return false;
        function = new SkewFunction(ax, ay);
        return true;
    }

    private static bool TryMatrix(string[] parts, [NotNullWhen(true)] out TransformFunction? function)
    {
        function = null;
        if (parts.Length != 6) return false;
        var m = new float[6];
        for (int i = 0; i < 6; i++)
        {
            if (!LengthParser.TryParseNumber(parts[i], out m[i])) return false;
        }
        function = new MatrixFunction(new Affine2D(m[0], m[1], m[2], m[3], m[4], m[5]));
        return true;
    }

    /// <summary>A plain length or percentage (keywords refused).</summary>
    private static bool TryLength(string token, in ValueContext context, out Length value)
    {
        return LengthParser.TryParse(token, context, LengthKeywords.Nothing, true, out value) && value.Kind == LengthKind.Value;
    }
}
