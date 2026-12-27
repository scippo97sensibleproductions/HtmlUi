#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Broad hunting probes: stages that are usually cheap but bite at scale (unknown heavy hitters).</summary>
[MemoryDiagnoser]
public class HuntingBenchmarks
{
    [Params(1000, 5000)] public int Elements;
    private UiPage page = null!;
    private Document doc = null!;
    private double time;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        doc = page.Document;
    }

    [IterationSetup] public void ResetTime() => time = 0;

    [Benchmark] public Element? GetElementById() => doc.GetElementById("b" + (Elements - 1));

    [Benchmark] public int CountElements()
    {
        int n = 0;
        foreach (var _ in doc.Elements) n++;
        return n;
    }

    [Benchmark] public bool IdleFrame() => page.Update(time += 0.016);

    [Benchmark] public Element? HitCenter() => page.HitTest(960, 540);

    [Benchmark] public void PointerMoveNoop() => page.PointerMove(960, 540);

    [Benchmark] public string SerializeSubtree() => doc.GetElementById("b0")?.InnerHtml ?? "";

    [Benchmark] public void DeepParse() => HtmlParser.Parse(Pages.Deep(256), "deep.html", new DiagnosticBag());

    [Benchmark] public void WideSiblingStyle()
    {
        var loader = new MemoryLoader().Add("w.html", Pages.Wide(Elements));
        var p = UiPage.Load("w.html", loader, new NoImages());
        p.SetViewport(800, 600);
        p.Update(0);
    }
}
