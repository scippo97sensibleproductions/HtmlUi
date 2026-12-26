#nullable enable
namespace HtmlUi.Css;

/// <summary>One function of a transform list. A new function is one new type here and one line in TransformParser.</summary>
public abstract record TransformFunction
{
    /// <summary>The matrix of the function for a box of the given size, which percentages refer to.</summary>
    public abstract Affine2D ToMatrix(float width, float height);

    /// <summary>The same function with values that change nothing; the partner when an animation starts from none.</summary>
    internal abstract TransformFunction WithoutEffect { get; }

    /// <summary>A value between this one and another of the same type.</summary>
    internal abstract TransformFunction MixWith(TransformFunction other, float t);
}
