#nullable enable
namespace HtmlUi.Css;

/// <summary>
/// The size of a grid column or row as a smallest and a largest size; 100px stands for both. A track in fr has a Flex
/// factor, which takes the place of the largest size.
/// </summary>
public readonly record struct GridTrackSize(Length Min, Length Max, float? Flex = null)
{
    /// <summary>As large as the content, and larger when there is space left.</summary>
    public static GridTrackSize Auto => new(Length.Auto, Length.Auto);

    /// <summary>The same smallest and largest size.</summary>
    public static GridTrackSize Of(Length size) => new(size, size);

    /// <summary>A share of the free space, as 1fr.</summary>
    public static GridTrackSize Fraction(float flex) => new(Length.Auto, Length.Auto, flex);
}
