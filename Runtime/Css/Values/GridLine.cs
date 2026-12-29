#nullable enable
namespace HtmlUi.Css;

/// <summary>One edge of a grid child. Lines count from 1, or from -1 backwards from the end of the written tracks.</summary>
public readonly record struct GridLine(GridLineKind Kind, int Number)
{
    /// <summary>The grid finds a place itself.</summary>
    public static GridLine Auto => default;

    /// <summary>The line with this number.</summary>
    public static GridLine At(int number) => new(GridLineKind.Line, number);

    /// <summary>As many tracks from the opposite edge.</summary>
    public static GridLine Span(int tracks) => new(GridLineKind.Span, tracks);
}
