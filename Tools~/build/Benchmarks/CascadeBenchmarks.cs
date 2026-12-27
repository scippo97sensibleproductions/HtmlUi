#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Benchmarks;

/// <summary>Cascade/restyle: full-DOM restyle on style dirty is the known heavy hitter.</summary>
[MemoryDiagnoser]
public class CascadeBenchmarks
{
    [Params(100, 1000)] public int Elements;
    private UiPage page = null!;
    private Element target = null!;
    private double time;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        target = page.Document.GetElementById("b0")!;
    }

    [IterationSetup] public void ResetTime() => time = 0;

    /// <summary>One style-changing interaction: SetStyle + Update forces restyle of the document.</summary>
    [Benchmark] public bool SetStyleAndUpdate()
    {
        target.SetStyle("color", "#f00");
        return page.Update(time += 0.016);
    }

    /// <summary>Attribute change that invalidates style (class toggle).</summary>
    [Benchmark] public bool ToggleClassAndUpdate()
    {
        target.ClassList.Toggle("tick");
        return page.Update(time += 0.016);
    }

    /// <summary>Hover move: pseudo-state flip + update.</summary>
    [Benchmark] public void HoverAndUpdate()
    {
        page.PointerMove(100, 100);
        page.Update(time += 0.016);
    }
}
