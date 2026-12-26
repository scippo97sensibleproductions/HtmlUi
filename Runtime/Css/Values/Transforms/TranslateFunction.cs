#nullable enable
namespace HtmlUi.Css;

/// <summary>translate(), translateX() and translateY().</summary>
public sealed record TranslateFunction(Length X, Length Y) : TransformFunction
{
    /// <inheritdoc />
    public override Affine2D ToMatrix(float width, float height) => Affine2D.Translate(X.Resolve(width, 0f), Y.Resolve(height, 0f));

    /// <summary>Zero translation, for blending against a missing transform.</summary>
    internal override TransformFunction WithoutEffect => new TranslateFunction(Length.Zero, Length.Zero);

    /// <summary>Blends lengths with another translate(); anything else stays as-is.</summary>
    internal override TransformFunction MixWith(TransformFunction other, float t)
        => other is TranslateFunction to ? new TranslateFunction(Mix.Length(X, to.X, t), Mix.Length(Y, to.Y, t)) : this;
}
