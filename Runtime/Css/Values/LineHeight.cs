#nullable enable
namespace HtmlUi.Css;

/// <summary>A line-height as written: px, a Factor of the font size that children apply to their own size, or neither for normal.</summary>
internal readonly record struct LineHeight(float? Px, float? Factor)
{
    /// <summary><c>normal</c>: each font's own line height.</summary>
    public static LineHeight Normal => default;

    public float? For(float fontSize) => Factor * fontSize ?? Px;
}
