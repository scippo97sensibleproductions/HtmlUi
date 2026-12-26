#nullable enable
namespace HtmlUi.Css;

/// <summary>scale(), scaleX() and scaleY().</summary>
public sealed record ScaleFunction(float X, float Y) : TransformFunction
{
    /// <inheritdoc />
    public override Affine2D ToMatrix(float width, float height) => Affine2D.Scale(X, Y);

    /// <summary>Unit scale, for blending against a missing transform.</summary>
    internal override TransformFunction WithoutEffect => new ScaleFunction(1f, 1f);

    /// <summary>Blends factors with another scale(); anything else stays as-is.</summary>
    internal override TransformFunction MixWith(TransformFunction other, float t)
        => other is ScaleFunction to ? new ScaleFunction(Mix.Float(X, to.X, t), Mix.Float(Y, to.Y, t)) : this;
}
