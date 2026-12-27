#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Layout: full relayout vs incremental (content-version reuse) is the number to defend.</summary>
[MemoryDiagnoser]
public class LayoutBenchmarks
{
    [Params(200, 2000)] public int Elements;
    private UiPage page = null!;
    private double time;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
    }

    [IterationSetup] public void ResetTime() => time = 0;

    /// <summary>Idle update: nothing changed, must stay near-free (Rule 5).</summary>
    [Benchmark] public bool IdleUpdate() => page.Update(time += 0.016);

    /// <summary>Viewport resize forces full relayout.</summary>
    [Benchmark] public void ResizeRelayout()
    {
        page.SetViewport(1921, 1081);
        page.Update(time += 0.016);
        page.SetViewport(1920, 1080);
        page.Update(time += 0.016);
    }

    /// <summary>Text change lays out ancestors only (incremental reuse).</summary>
    [Benchmark] public bool TextChangeLayout()
    {
        var el = page.Document.GetElementById("b0");
        if (el != null) el.TextContent = "Changed text " + (time * 1000);
        return page.Update(time += 0.016);
    }
}
