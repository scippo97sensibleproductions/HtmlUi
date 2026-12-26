#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>skew(), skewX() and skewY().</summary>
public sealed record SkewFunction(float DegreesX, float DegreesY) : TransformFunction
{
    /// <inheritdoc />
    public override Affine2D ToMatrix(float width, float height) => new(1f, Tan(DegreesY), Tan(DegreesX), 1f, 0f, 0f);

    /// <summary>Zero skew, for blending against a missing transform.</summary>
    internal override TransformFunction WithoutEffect => new SkewFunction(0f, 0f);

    /// <summary>Blends angles with another skew(); anything else stays as-is.</summary>
    internal override TransformFunction MixWith(TransformFunction other, float t)
        => other is SkewFunction to ? new SkewFunction(Mix.Float(DegreesX, to.DegreesX, t), Mix.Float(DegreesY, to.DegreesY, t)) : this;

    private static float Tan(float degrees) => MathF.Tan(degrees * (MathF.PI / 180f));
}
