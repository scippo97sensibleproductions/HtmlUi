#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Composes a filter list into one 4x3 colour matrix (row-major R,G,B,A; the last column is the
/// offset, applied in premultiplied space). Blur is not a matrix: it rides separately in Blur.
/// Individual matrices follow the CSS Filter Effects spec (sRGB, premultiplied).
/// </summary>
internal static class LayerFilter
{
    /// <summary>The composed 4x4 matrix of a filter list (offsets included), blur skipped.</summary>
    public static float[] Matrix(CssFilters filter)
    {
        float[] result = Identity();
        foreach (var step in filter.Items)
        {
            if (step.Kind == FilterKind.Blur) continue;
            Multiply(result, Of(step));
        }
        return result;
    }

    private static float[] Identity() => [1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f];
    private static float[] MatrixOf(float r0, float r1, float r2, float r3, float g0, float g1, float g2, float g3, float b0, float b1, float b2, float b3, float a0, float a1, float a2, float a3)
        => [r0, r1, r2, r3, g0, g1, g2, g3, b0, b1, b2, b3, a0, a1, a2, a3];

    private static float[] Of(CssFilterOperation step)
    {
        float a = step.Amount;
        return step.Kind switch
        {
            FilterKind.Brightness => MatrixOf(a, 0, 0, 0, 0, a, 0, 0, 0, 0, a, 0, 0, 0, 0, 1),
            FilterKind.Contrast => MatrixOf(a, 0, 0, 0.5f * (1f - a), 0, a, 0, 0.5f * (1f - a), 0, 0, a, 0.5f * (1f - a), 0, 0, 0, 1),
            FilterKind.Opacity => MatrixOf(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, a),
            FilterKind.Invert => MatrixOf(
                1f - 2f * a, 0, 0, a,
                0, 1f - 2f * a, 0, a,
                0, 0, 1f - 2f * a, a,
                0, 0, 0, 1),
            FilterKind.Grayscale => SaturateMatrix(1f - a),
            FilterKind.Saturate => SaturateMatrix(a),
            FilterKind.Sepia => SepiaMatrix(a),
            _ => MatrixOf(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1),
        };
    }

    private static float[] SaturateMatrix(float s)
    {
        const float lr = 0.2126f, lg = 0.7152f, lb = 0.0722f;
        return MatrixOf(
            lr + 0.7874f * s, lg - 0.7152f * s, lb - 0.0722f * s, 0,
            lr - 0.2126f * s, lg + 0.2848f * s, lb - 0.0722f * s, 0,
            lr - 0.2126f * s, lg - 0.7152f * s, lb + 0.9278f * s, 0,
            0, 0, 0, 1);
    }

    private static float[] SepiaMatrix(float a)
    {
        float[] full =
        [
            0.393f, 0.769f, 0.189f, 0,
            0.349f, 0.686f, 0.168f, 0,
            0.272f, 0.534f, 0.131f, 0,
            0, 0, 0, 1,
        ];
        float[] identity = Identity();
        for (int i = 0; i < 16; i++)
            full[i] = identity[i] + (full[i] - identity[i]) * a;
        return full;
    }

    /// <summary>result = step * result, applied to a column colour.</summary>
    private static void Multiply(float[] result, float[] step)
    {
        Span<float> next = stackalloc float[16];
        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                float sum = 0f;
                for (int k = 0; k < 4; k++) sum += step[row * 4 + k] * result[k * 4 + col];
                next[row * 4 + col] = sum;
            }
        next.CopyTo(result);
    }
}
