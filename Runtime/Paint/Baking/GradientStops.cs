#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;
using System.Collections.Immutable;

namespace HtmlUi.Paint;

/// <summary>Resolved stop positions in gradient space, ready for sampling.</summary>
internal sealed class GradientStops
{
    /// <summary>Stop colours in order.</summary>
    public Color4[] Colors { get; }

    /// <summary>Resolved monotonic positions in gradient space.</summary>
    public float[] Positions { get; }

    /// <summary>Last minus first position (the repeating period when repeating).</summary>
    public float Span { get; }

    // Positions (measured through the repeating wrap, when repeating) that need supersampling
    // nearby: every close pair (hard edge), plus the wrap seam when the end colours differ.
    public float[] HardEdgePositions { get; }

    /// <summary>Builds the span from the resolved positions.</summary>
    private GradientStops(Color4[] colors, float[] positions, float[] hardEdges)
    {
        Colors = colors;
        Positions = positions;
        Span = positions.Length > 0 ? positions[^1] - positions[0] : 0f;
        HardEdgePositions = hardEdges;
    }

    /// <summary>
    /// Turns author stops into a monotonic table in CSS order: first/last default to 0/1, then every
    /// positioned stop is clamped up to the largest earlier position, then missing ones spread evenly.
    /// </summary>
    public static GradientStops Build(GradientImage image, float length, float devicePerCss, bool repeating, bool hasSeam)
    {
        ImmutableArray<GradientStop> stops = image.Stops;
        int n = stops.Length;
        if (n == 0)
        {
            return new GradientStops([], [], []);
        }

        var colors = new Color4[n];
        var positions = new float[n];
        var has = new bool[n];
        for (int i = 0; i < n; i++)
        {
            colors[i] = stops[i].Color;
            if (stops[i].Position is { } pos && pos.Kind == LengthKind.Value)
            {
                float px = pos.Px * devicePerCss + pos.Percent / 100f * length;
                positions[i] = length > 0f ? px / length : 0f;
                has[i] = true;
            }
        }

        if (!has[0]) { positions[0] = 0f; has[0] = true; }
        if (!has[^1]) { positions[^1] = 1f; has[^1] = true; }

        // Clamp positioned stops up before spreading the missing ones (CSS fix-up order).
        float largest = positions[0];
        for (int i = 1; i < n; i++)
        {
            if (!has[i]) continue;
            if (positions[i] < largest) positions[i] = largest;
            else largest = positions[i];
        }

        int i0 = 0;
        while (i0 < n)
        {
            if (has[i0]) { i0++; continue; }
            int j = i0;
            while (!has[j]) j++;
            float a = positions[i0 - 1], b = positions[j];
            int count = j - i0;
            for (int k = 0; k < count; k++)
            {
                positions[i0 + k] = a + (b - a) * (k + 1) / (float)(count + 1);
                has[i0 + k] = true;
            }
            i0 = j;
        }

        // Hard edges: neighbouring stops closer than one device px (in gradient units).
        var edges = new List<float>();
        if (length > 0f)
        {
            float thresh = 1f / length;
            for (int i = 1; i < n; i++)
            {
                if (positions[i] - positions[i - 1] < thresh) edges.Add(positions[i]);
            }
        }
        // Wrap seam: colours at the two ends differ, so the jump needs anti-aliasing too.
        bool seam = n >= 2 && colors[0] != colors[^1] && (repeating || hasSeam);
        if (seam)
        {
            edges.Add(positions[^1]);
        }
        return new GradientStops(colors, positions, edges.ToArray());
    }
}
