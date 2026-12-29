#nullable enable
namespace HtmlUi.Css;

/// <summary>One side of border-image-width or border-image-outset: a multiple of the border width plus a length. An auto length stands for the size of the slice.</summary>
public readonly record struct BorderImageLength(float Factor, Length Length)
{
    /// <summary>The <c>auto</c> keyword: as thick as the slice of the picture.</summary>
    public static BorderImageLength Auto => new(0f, Length.Auto);

    /// <summary>A multiple of the border width.</summary>
    public static BorderImageLength Times(float factor) => new(factor, Length.Zero);

    /// <summary>The size in px; percentages refer to the basis.</summary>
    public float Resolve(float borderWidth, float basis, float slice) => Length.IsAuto ? slice : Factor * borderWidth + Length.Resolve(basis, 0f);
}
