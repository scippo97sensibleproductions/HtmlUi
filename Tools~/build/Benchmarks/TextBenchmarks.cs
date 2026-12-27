#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Text pipeline: shaping, line breaking, glyph atlas growth.</summary>
[MemoryDiagnoser]
public class TextBenchmarks
{
    [Params(20, 100)] public int Paragraphs;
    private UiPage page = null!;
    private double time;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.TextHeavy(Paragraphs));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
    }

    [IterationSetup] public void ResetTime() => time = 0;

    /// <summary>Full text relayout after a width change.</summary>
    [Benchmark] public void TextRelayout()
    {
        page.SetViewport(1921, 1080);
        page.Update(time += 0.1);
        page.SetViewport(1920, 1080);
        page.Update(time += 0.1);
    }

    /// <summary>Atlas page count after shaping (growth pressure indicator).</summary>
    [Benchmark] public int AtlasPages() => page.Atlas.Pages.Count;
}
