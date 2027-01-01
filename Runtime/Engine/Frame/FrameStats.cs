#nullable enable

namespace HtmlUi.Engine;

/// <summary>What the last frame spent, filled only while <see cref="UiPage.FrameStatsEnabled"/> is on.</summary>
public readonly record struct FrameStats(
    double StyleMs,
    double LayoutMs,
    double PaintMs,
    int Restyled,
    int SkippedByCache,
    int Vertices,
    int Indexes,
    int Batches,
    int Layers);
