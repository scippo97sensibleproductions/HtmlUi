#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// The three columns, or the three rows, of a border image: the lines between them on the page (Start to End), and the
/// cuts in the picture. An edge without a neighbour fades out; one that touches the next slice does not, or both would let the background through.
/// </summary>
internal readonly record struct SliceAxis(
    float Start, float InnerFrom, float InnerTo, float End, float Picture, float FirstSlice, float LastSlice, float Middle, float Texel)
{
    /// <summary>The left column or the top row.</summary>
    public SliceRun Leading(bool isJoined)
        => SliceRun.Of(BorderImageRepeat.Stretch, Start, InnerFrom, 0f, new SliceSource(0f, FirstSlice, Texel), Start, isJoined ? End : InnerFrom);

    /// <summary>The right column or the bottom row.</summary>
    public SliceRun Trailing(bool isJoined)
        => SliceRun.Of(BorderImageRepeat.Stretch, InnerTo, End, 0f, new SliceSource(Picture - LastSlice, Picture, Texel), isJoined ? Start : InnerTo, End);

    /// <summary>What lies between them, in tiles of the given size.</summary>
    public SliceRun Between(BorderImageRepeat repeat, float tile)
        => SliceRun.Of(repeat, InnerFrom, InnerTo, tile, new SliceSource(FirstSlice, FirstSlice + Middle, Texel), Start, End);

    /// <summary>True when the two corners beside a side touch it, or each other because it has no length.</summary>
    public bool IsJoined(in SliceRun side) => InnerTo <= InnerFrom || side.Count > 0 && side.IsClosed;
}
