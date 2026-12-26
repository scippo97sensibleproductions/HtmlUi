#nullable enable
using System.Collections.Immutable;
using System.Linq;

namespace HtmlUi.Css;

/// <summary>The background-* lists as written; the images decide how many layers there are, shorter lists repeat.</summary>
internal sealed record BackgroundLists
{
    /// <summary>Initial values: no image (null), auto size, 0% 0% position, repeat.</summary>
    public static BackgroundLists Initial { get; } = new();

    /// <summary>One entry per layer; a null image stands for <c>none</c> and produces no layer.</summary>
    public ImmutableArray<CssImage?> Images { get; init; } = [null];

    /// <summary>Per-layer sizes (mode, width, height), repeated cyclically when shorter than the image list.</summary>
    public ImmutableArray<(BackgroundSizeMode Mode, Length X, Length Y)> Sizes { get; init; } = [(BackgroundSizeMode.Auto, Length.Auto, Length.Auto)];

    /// <summary>Per-layer positions, repeated cyclically.</summary>
    public ImmutableArray<(Length X, Length Y)> Positions { get; init; } = [(Length.FromPercent(0f), Length.FromPercent(0f))];

    /// <summary>Per-layer repeat modes, repeated cyclically.</summary>
    public ImmutableArray<(BackgroundRepeat X, BackgroundRepeat Y)> Repeats { get; init; } = [(BackgroundRepeat.Repeat, BackgroundRepeat.Repeat)];

    /// <summary>One layer per image, with the other lists repeated cyclically; layers without an image are left out.</summary>
    public ImmutableArray<BackgroundLayer> ToLayers()
    {
        var layers = new System.Collections.Generic.List<BackgroundLayer>(Images.Length);
        for (int i = 0; i < Images.Length; i++)
        {
            CssImage? image = Images[i];
            if (image is null) continue;
            var size = Sizes[i % Sizes.Length];
            var position = Positions[i % Positions.Length];
            var repeat = Repeats[i % Repeats.Length];
            layers.Add(new BackgroundLayer
            {
                Image = image,
                SizeMode = size.Mode,
                SizeX = size.X,
                SizeY = size.Y,
                PositionX = position.X,
                PositionY = position.Y,
                RepeatX = repeat.X,
                RepeatY = repeat.Y,
            });
        }
        return [.. layers];
    }

    /// <summary>The reverse of <see cref="ToLayers"/>; a layer without an image becomes a null image entry.</summary>
    public static BackgroundLists FromLayers(ImmutableArray<BackgroundLayer> layers)
    {
        if (layers.Length == 0) return new BackgroundLists { Images = [null] };
        return new BackgroundLists
        {
            Images = [.. layers.Select(static l => l.Image)],
            Sizes = [.. layers.Select(static l => (l.SizeMode, l.SizeX, l.SizeY))],
            Positions = [.. layers.Select(static l => (l.PositionX, l.PositionY))],
            Repeats = [.. layers.Select(static l => (l.RepeatX, l.RepeatY))],
        };
    }
}
