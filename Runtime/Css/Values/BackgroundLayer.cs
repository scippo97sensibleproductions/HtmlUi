#nullable enable
namespace HtmlUi.Css;

/// <summary>One background layer; the first layer paints on top, as in CSS.</summary>
public sealed record BackgroundLayer
{
    /// <summary>The picture or gradient; null means no image for this layer.</summary>
    public CssImage? Image { get; init; }

    /// <summary>How the image size is derived (auto, cover, contain, explicit).</summary>
    public BackgroundSizeMode SizeMode { get; init; }

    /// <summary>Tile width for explicit sizes.</summary>
    public Length SizeX { get; init; }

    /// <summary>Tile height for explicit sizes.</summary>
    public Length SizeY { get; init; }

    /// <summary>Horizontal position of the first tile.</summary>
    public Length PositionX { get; init; }

    /// <summary>Vertical position of the first tile.</summary>
    public Length PositionY { get; init; }

    /// <summary>Whether tiles repeat horizontally.</summary>
    public BackgroundRepeat RepeatX { get; init; }

    /// <summary>Whether tiles repeat vertically.</summary>
    public BackgroundRepeat RepeatY { get; init; }
}
