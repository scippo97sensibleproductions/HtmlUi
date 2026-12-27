#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>
/// A 2D affine matrix in y-down space, the result of a transform function list. Points map as
/// (x, y) → (A·x + C·y + E, B·x + D·y + F), matching CSS matrix(a, b, c, d, e, f).
/// </summary>
public readonly record struct Affine2D
{
    /// <summary>x scale/shear term.</summary>
    public float A { get; }

    /// <summary>y-from-x term.</summary>
    public float B { get; }

    /// <summary>x-from-y term.</summary>
    public float C { get; }

    /// <summary>y scale term.</summary>
    public float D { get; }

    /// <summary>x translation.</summary>
    public float E { get; }

    /// <summary>y translation.</summary>
    public float F { get; }

    /// <summary>Builds a matrix from its six CSS entries.</summary>
    public Affine2D(float a, float b, float c, float d, float e, float f)
    {
        A = a; B = b; C = c; D = d; E = e; F = f;
    }

    /// <summary>Identity matrix.</summary>
    public static Affine2D Identity => new Affine2D(1f, 0f, 0f, 1f, 0f, 0f);

    /// <summary>Translation by (tx, ty).</summary>
    public static Affine2D Translate(float tx, float ty) => new Affine2D(1f, 0f, 0f, 1f, tx, ty);

    /// <summary>Axis-aligned scale by (sx, sy).</summary>
    public static Affine2D Scale(float sx, float sy) => new Affine2D(sx, 0f, 0f, sy, 0f, 0f);

    /// <summary>Rotation by degrees; positive is clockwise in y-down space as in CSS.</summary>
    public static Affine2D RotateDegrees(float deg)
    {
        float rad = deg * (MathF.PI / 180f);
        float cos = MathF.Cos(rad);
        float sin = MathF.Sin(rad);
        return new Affine2D(cos, sin, -sin, cos, 0f, 0f);
    }

    /// <summary>Determinant; zero means singular and un-invertible.</summary>
    public float Determinant => A * D - B * C;

    /// <summary>Applies this matrix to a point.</summary>
    public (float X, float Y) TransformPoint(float x, float y) =>
        (A * x + C * y + E, B * x + D * y + F);

    /// <summary>Returns this followed by other, so other applies first to points.</summary>
    public Affine2D Multiply(Affine2D other) => new Affine2D(
        A * other.A + C * other.B,
        B * other.A + D * other.B,
        A * other.C + C * other.D,
        B * other.C + D * other.D,
        A * other.E + C * other.F + E,
        B * other.E + D * other.F + F);

    /// <summary>Inverse matrix, or Identity when singular so callers never throw on bad content.</summary>
    public Affine2D Invert()
    {
        float det = Determinant;
        if (!float.IsFinite(det) || det == 0f || MathF.Abs(det) < 1e-12f) return Identity;
        float inv = 1f / det;
        if (!float.IsFinite(inv)) return Identity;
        float a = D * inv;
        float b = -B * inv;
        float c = -C * inv;
        float d = A * inv;
        float e = -(a * E + c * F);
        float f = -(b * E + d * F);
        if (!float.IsFinite(a) || !float.IsFinite(b) || !float.IsFinite(c) || !float.IsFinite(d)
            || !float.IsFinite(e) || !float.IsFinite(f)) return Identity;
        return new Affine2D(a, b, c, d, e, f);
    }

    /// <summary>True when every entry is finite.</summary>
    public bool IsFinite => float.IsFinite(A) && float.IsFinite(B) && float.IsFinite(C)
        && float.IsFinite(D) && float.IsFinite(E) && float.IsFinite(F);

    /// <summary>True when the transform is a pure translation with unit scale, so texels map 1:1.</summary>
    public bool IsPureTranslation => A == 1f && B == 0f && C == 0f && D == 1f;

    /// <summary>
    /// Uniform scale magnitude from the absolute determinant, used for glyph pixel size. A mirror
    /// (negative determinant, e.g. scaleX(-1)) still has a positive glyph size.
    /// </summary>
    public float UniformScale
    {
        get
        {
            float det = MathF.Abs(Determinant);
            if (!float.IsFinite(det)) return 0f;
            return MathF.Sqrt(det);
        }
    }

    /// <summary>Device px per local unit perpendicular to the local x and y edges, for edge ramps.</summary>
    public (float Ax, float Ay) AxisMagnitudes()
    {
        // Vertex coords are d = M p, local LX = M^-1 linear * d. grad LX is row 0 of M^-1,
        // and AX = 1 / |grad LX| so an edge ramp spans one device pixel regardless of scale.
        var inv = Invert();
        float gx = MathF.Sqrt(inv.A * inv.A + inv.C * inv.C);
        float gy = MathF.Sqrt(inv.B * inv.B + inv.D * inv.D);
        float ax = !float.IsFinite(gx) || gx <= 0f ? 1f : 1f / gx;
        float ay = !float.IsFinite(gy) || gy <= 0f ? 1f : 1f / gy;
        return (ax, ay);
    }
}
