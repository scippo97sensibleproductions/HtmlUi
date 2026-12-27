#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Paint/display-list building, incl. clip-path re-triangulation on scroll.</summary>
[MemoryDiagnoser]
public class PaintBenchmarks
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

    [Benchmark] public int VertexCountAfterPaint()
    {
        page.Update(time += 0.016);
        return page.DisplayList.VertexCount;
    }

    /// <summary>Scroll repaint: PaintOrder rebuild + clip re-cut.</summary>
    [Benchmark] public void ScrollRepaint()
    {
        page.Wheel(0, 120);
        page.Update(time += 0.016);
        page.Wheel(0, -120);
        page.Update(time += 0.016);
    }
}
