#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Evaluates a calc() body into px plus percent because mixed-unit arithmetic is a core CSS requirement.</summary>
internal static class CalcParser
{
    private const int MaxNestingDepth = 32;

    /// <summary>Evaluates the inside of a calc() (without the wrapper) into a Length.</summary>
    public static bool TryEvaluate(string expression, in ValueContext context, out Length result)
    {
        result = Length.Zero;
        if (string.IsNullOrWhiteSpace(expression)) return false;
        var cursor = new SpanCursor(expression.AsSpan());
        if (!TryParseExpr(ref cursor, context, 0, out CalcValue value)) return false;
        cursor.SkipWhitespace();
        if (!cursor.AtEnd) return false;
        if (value.IsNumber) return value.Unitless == 0f;
        result = new Length(LengthKind.Value, value.Px, value.Percent);
        return true;
    }

    /// <summary>Sum level: terms joined by spaced + and -.</summary>
    private static bool TryParseExpr(ref SpanCursor cursor, in ValueContext context, int depth, out CalcValue value)
    {
        if (depth > MaxNestingDepth) { value = default; return false; }
        if (!TryParseTerm(ref cursor, context, depth, out value)) return false;
        while (HasSpacedBinaryOperator(cursor, out char op))
        {
            cursor.Advance();
            if (cursor.AtEnd || !char.IsWhiteSpace(cursor.Peek())) { value = default; return false; }
            cursor.SkipWhitespace();
            if (!TryParseTerm(ref cursor, context, depth, out CalcValue rhs)) return false;
            if (!TryCombineAdd(value, rhs, op == '-', out value)) return false;
        }
        return true;
    }

    /// <summary>True when a + or - with whitespace before it (and after, checked by the caller) is next.</summary>
    private static bool HasSpacedBinaryOperator(in SpanCursor cursor, out char op)
    {
        op = '\0';
        // Binary + and - require whitespace on both sides, as in CSS; "+2px" is a signed number, not an addition.
        // TryParseTerm already skipped trailing whitespace, so check the character before the cursor.
        if (cursor.Pos == 0 || !char.IsWhiteSpace(cursor.PeekAt(cursor.Pos - 1))) return false;
        if (cursor.AtEnd) return false;
        char next = cursor.Peek();
        if (next is not ('+' or '-')) return false;
        op = next;
        return true;
    }

    /// <summary>Product level: factors joined by * and / (no whitespace needed).</summary>
    private static bool TryParseTerm(ref SpanCursor cursor, in ValueContext context, int depth, out CalcValue value)
    {
        if (!TryParseFactor(ref cursor, context, depth, out value)) return false;
        while (true)
        {
            cursor.SkipWhitespace();
            if (cursor.AtEnd) break;
            char op = cursor.Peek();
            if (op is not ('*' or '/')) break;
            cursor.Advance();
            if (!TryParseFactor(ref cursor, context, depth, out CalcValue rhs)) return false;
            if (!TryCombineMulDiv(value, rhs, op, out value)) return false;
        }
        return true;
    }

    /// <summary>CSS type rules for * and /: at most one length side; division only by a number.</summary>
    private static bool TryCombineMulDiv(CalcValue a, CalcValue b, char op, out CalcValue result)
    {
        result = default;
        if (op == '*')
        {
            if (a.IsNumber && b.IsNumber) { result = CalcValue.Number(a.Unitless * b.Unitless); return true; }
            if (a.IsNumber) { result = CalcValue.Length(b.Px * a.Unitless, b.Percent * a.Unitless); return true; }
            if (b.IsNumber) { result = CalcValue.Length(a.Px * b.Unitless, a.Percent * b.Unitless); return true; }
            return false;
        }
        if (!b.IsNumber || b.Unitless == 0f) return false;
        result = a.IsNumber
            ? CalcValue.Number(a.Unitless / b.Unitless)
            : CalcValue.Length(a.Px / b.Unitless, a.Percent / b.Unitless);
        return true;
    }

    /// <summary>One operand: a group, a signed value, a nested calc(), or a number with unit.</summary>
    private static bool TryParseFactor(ref SpanCursor cursor, in ValueContext context, int depth, out CalcValue value)
    {
        value = default;
        if (depth > MaxNestingDepth) return false;
        cursor.SkipWhitespace();
        if (cursor.AtEnd) return false;
        char c = cursor.Peek();
        if (c == '(') return TryParseGroup(ref cursor, context, depth, out value);
        if (c is '+' or '-') return TryParseSigned(ref cursor, context, depth, c, out value);
        if (IsCalcStart(cursor)) return TryParseNestedCalc(ref cursor, context, depth, out value);
        return TryParseNumberWithUnit(ref cursor, context, out value);
    }

    /// <summary>A parenthesised sub-expression.</summary>
    private static bool TryParseGroup(ref SpanCursor cursor, in ValueContext context, int depth, out CalcValue value)
    {
        cursor.Advance();
        return TryParseExpr(ref cursor, context, depth + 1, out value)
               && TryConsumeClose(ref cursor);
    }

    /// <summary>A nested calc(...) as one operand.</summary>
    private static bool TryParseNestedCalc(ref SpanCursor cursor, in ValueContext context, int depth, out CalcValue value)
    {
        cursor.Advance(5);
        return TryParseExpr(ref cursor, context, depth + 1, out value)
               && TryConsumeClose(ref cursor);
    }

    /// <summary>Consumes the closing ')' of a group or nested calc().</summary>
    private static bool TryConsumeClose(ref SpanCursor cursor)
    {
        cursor.SkipWhitespace();
        if (cursor.AtEnd || cursor.Peek() != ')') return false;
        cursor.Advance();
        return true;
    }

    /// <summary>A sign attached directly to its operand (a spaced sign was the binary operator).</summary>
    private static bool TryParseSigned(ref SpanCursor cursor, in ValueContext context, int depth, char sign, out CalcValue value)
    {
        value = default;
        // Only a sign directly attached to a number is part of that number; a spaced sign is the binary operator.
        int save = cursor.Pos;
        cursor.Advance();
        if (cursor.AtEnd || char.IsWhiteSpace(cursor.Peek())) { cursor.Pos = save; return false; }
        if (cursor.Peek() == '(')
        {
            cursor.Advance();
            if (!TryParseExpr(ref cursor, context, depth + 1, out CalcValue innerGroup)) return false;
            if (!TryConsumeClose(ref cursor)) return false;
            value = sign == '-' ? Negate(innerGroup) : innerGroup;
            return true;
        }
        // Stacked signs (calc(---10px)) are invalid: a signed factor may not itself start with a sign.
        if (cursor.Peek() is '+' or '-')
        {
            cursor.Pos = save;
            return false;
        }
        if (!TryParseFactor(ref cursor, context, depth + 1, out CalcValue inner)) { cursor.Pos = save; return false; }
        value = sign == '-' ? Negate(inner) : inner;
        return true;
    }

    /// <summary>A number, percent, or number+unit; units convert through the value context.</summary>
    private static bool TryParseNumberWithUnit(ref SpanCursor cursor, in ValueContext context, out CalcValue value)
    {
        value = default;
        if (!ValueTokenizer.TryReadNumber(cursor.Remaining, 0, out float number, out int consumed)) return false;
        cursor.Advance(consumed);
        if (!cursor.AtEnd && cursor.Peek() == '%')
        {
            cursor.Advance();
            value = CalcValue.Length(0f, number);
            return true;
        }
        if (!ValueTokenizer.TryReadIdentifier(cursor.Remaining, 0, out string unit, out int unitEnd))
        {
            value = CalcValue.Number(number);
            return true;
        }
        cursor.Advance(unitEnd);
        if (!LengthParser.TryUnitFactor(unit, context, out float factor)) return false;
        value = CalcValue.Length(number * factor, 0f);
        return true;
    }

    /// <summary>True when a nested calc( starts here.</summary>
    private static bool IsCalcStart(in SpanCursor cursor)
    {
        var rest = cursor.Remaining;
        return rest.Length >= 5 && rest[..5].Equals("calc(", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>CSS type rules for + and -: numbers with numbers, lengths with lengths (and zero).</summary>
    private static bool TryCombineAdd(CalcValue a, CalcValue b, bool subtract, out CalcValue result)
    {
        float s = subtract ? -1f : 1f;
        if (a.IsNumber && b.IsNumber) { result = CalcValue.Number(a.Unitless + s * b.Unitless); return true; }
        if (a.IsNumber)
        {
            if (a.Unitless != 0f) { result = default; return false; }
            result = subtract ? CalcValue.Length(-b.Px, -b.Percent) : b;
            return true;
        }
        if (b.IsNumber)
        {
            if (b.Unitless != 0f) { result = default; return false; }
            result = a;
            return true;
        }
        result = CalcValue.Length(a.Px + s * b.Px, a.Percent + s * b.Percent);
        return true;
    }

    /// <summary>Negates a number or both length parts.</summary>
    private static CalcValue Negate(CalcValue v)
    {
        return v.IsNumber ? CalcValue.Number(-v.Unitless) : CalcValue.Length(-v.Px, -v.Percent);
    }
}
