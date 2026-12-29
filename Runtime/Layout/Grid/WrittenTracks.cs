#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>The tracks of a template with auto-fill and auto-fit written out for the size of one container.</summary>
internal sealed class WrittenTracks
{
    /// <summary>Hides rounding noise when the tracks fit exactly.</summary>
    private const float Tolerance = 0.01f;

    private const int MaxTracks = 1000;

    private readonly bool dropsEmpty;
    private readonly GridSpan repeated;

    /// <summary>A NaN contentSize is unknown; the container's minimum or maximum size then says how often tracks repeat.</summary>
    public WrittenTracks(LayoutBox container, BoxAxis axis, float contentSize)
    {
        var template = axis.Horizontal ? container.Style.GridTemplateColumns : container.Style.GridTemplateRows;
        Sizes = [.. template.Leading];
        if (template.Repeat == GridRepeat.None) return;
        int count = CountOf(template, container, axis, contentSize);
        for (int i = 0; i < count; i++) Sizes.AddRange(template.Repeated);
        repeated = new(template.Leading.Length, count * template.Repeated.Length);
        dropsEmpty = template.Repeat == GridRepeat.Fit;
        Sizes.AddRange(template.Trailing);
    }

    /// <summary>All written tracks.</summary>
    public List<GridTrackSize> Sizes { get; }

    /// <summary>True for a track that vanishes when no item covers it.</summary>
    public bool VanishesWhenEmpty(int track) => dropsEmpty && repeated.Contains(track);

    /// <summary>As many as fit into the size or maximum size, or as fill the minimum size; at least one.</summary>
    private static int CountOf(GridTemplate template, LayoutBox container, BoxAxis axis, float size)
    {
        float edges = axis.EdgesOf(container);
        bool fits = true;
        if (float.IsNaN(size))
        {
            float limit = axis.Clamp(container, BoxSizer.MaxSize, float.NaN), least = axis.Clamp(container, 0f, float.NaN);
            fits = limit < BoxSizer.MaxSize;
            if (!fits && least <= edges) return 1;
            size = Math.Max(0f, (fits ? limit : least) - edges);
        }
        float gap = axis.Gap(container.Style, size), used = -gap, step = 0f;
        foreach (var track in template.Leading) used += SizeOf(track, size) + gap;
        foreach (var track in template.Trailing) used += SizeOf(track, size) + gap;
        foreach (var track in template.Repeated) step += Math.Max(1f, SizeOf(track, size)) + gap;
        float times = (size - used) / step;
        times = fits ? MathF.Floor(times + Tolerance / step) : MathF.Ceiling(times - Tolerance / step);
        int most = (MaxTracks - template.Leading.Length - template.Trailing.Length) / template.Repeated.Length;
        return (int)Math.Clamp(times, 1f, Math.Max(1, most));
    }

    /// <summary>The largest size when it is a length, else the smallest.</summary>
    private static float SizeOf(GridTrackSize track, float basis)
    {
        float min = BoxSizer.NonNegative(track.Min.Resolve(basis, 0f));
        return track.Flex == null && track.Max.Kind == LengthKind.Value ? Math.Max(min, BoxSizer.NonNegative(track.Max.Resolve(basis, 0f))) : min;
    }
}
