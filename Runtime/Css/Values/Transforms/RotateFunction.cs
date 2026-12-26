#nullable enable
namespace HtmlUi.Css;

/// <summary>rotate(), clockwise.</summary>
public sealed record RotateFunction(float Degrees) : TransformFunction
{
    /// <inheritdoc />
    public override Affine2D ToMatrix(float width, float height) => Affine2D.RotateDegrees(Degrees);

    /// <summary>The identity rotation, for blending against a missing transform.</summary>
    internal override TransformFunction WithoutEffect => new RotateFunction(0f);

    /// <summary>Blends angles with another rotate(); anything else stays as-is.</summary>
    internal override TransformFunction MixWith(TransformFunction other, float t)
        => other is RotateFunction to ? new RotateFunction(Mix.Float(Degrees, to.Degrees, t)) : this;
}
