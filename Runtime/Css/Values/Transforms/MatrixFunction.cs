#nullable enable
namespace HtmlUi.Css;

/// <summary>matrix(a, b, c, d, e, f).</summary>
public sealed record MatrixFunction(Affine2D Matrix) : TransformFunction
{
    /// <inheritdoc />
    public override Affine2D ToMatrix(float width, float height) => Matrix;

    /// <summary>The identity matrix, for blending against a missing transform.</summary>
    internal override TransformFunction WithoutEffect => new MatrixFunction(Affine2D.Identity);

    /// <summary>Blends entry-wise with another matrix(); anything else stays as-is.</summary>
    internal override TransformFunction MixWith(TransformFunction other, float t)
    {
        if (other is not MatrixFunction { Matrix: var to }) return this;
        return new MatrixFunction(new Affine2D(
            Mix.Float(Matrix.A, to.A, t), Mix.Float(Matrix.B, to.B, t), Mix.Float(Matrix.C, to.C, t),
            Mix.Float(Matrix.D, to.D, t), Mix.Float(Matrix.E, to.E, t), Mix.Float(Matrix.F, to.F, t)));
    }
}
