#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Input paths: hit testing, focus navigation, event dispatch.</summary>
[MemoryDiagnoser]
public class InputBenchmarks
{
    [Params(500, 2000)] public int Elements;
    private UiPage page = null!;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
    }

    [Benchmark] public Element? HitTest() => page.HitTest(960, 540);

    [Benchmark] public bool NavigateDown() => page.Navigate(NavDirection.Down);

    [Benchmark] public void PointerMoveSweep()
    {
        for (int x = 0; x < 1920; x += 120) page.PointerMove(x, 100);
    }
}
