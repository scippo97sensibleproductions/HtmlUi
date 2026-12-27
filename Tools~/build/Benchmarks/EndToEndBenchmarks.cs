#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Whole pipeline: load + first paint, and animated frames.</summary>
[MemoryDiagnoser]
public class EndToEndBenchmarks
{
    [Params(200, 1000)] public int Elements;
    private string html = "";

    [GlobalSetup] public void Setup() => html = Pages.Page(Elements);

    /// <summary>Cold load: parse, style, layout, paint.</summary>
    [Benchmark] public UiPage ColdLoad()
    {
        var loader = new MemoryLoader().Add("bench.html", html);
        var page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        return page;
    }

    /// <summary>Sixty animated frames on a loaded page.</summary>
    [Benchmark] public void SixtyFrames()
    {
        var loader = new MemoryLoader().Add("bench.html", html);
        var page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        for (int f = 1; f <= 60; f++) page.Update(f / 60.0);
    }
}
