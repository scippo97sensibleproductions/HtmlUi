#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;

namespace HtmlUi.Benchmarks;

/// <summary>The known heavy hitters future versions must beat. Each names the suspect path.</summary>
[MemoryDiagnoser]
public class HeavyBenchmarks
{
    [Params(500, 2000)] public int Elements;
    private UiPage page = null!;
    private Element root = null!;
    private double time;
    private int frame;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        root = page.Document.Root!;
    }

    [IterationSetup]
    public void Reset()
    {
        time = 0;
        frame = 0;
    }

    /// <summary>Full-DOM restyle on a style dirty (inherited animation pattern).</summary>
    [Benchmark] public bool InheritedRestyle()
    {
        root.SetStyle("color", frame++ % 2 == 0 ? "#f00" : "#00f");
        return page.Update(time += 0.016);
    }

    /// <summary>InnerHtml replace on a large subtree (parse + detach + register).</summary>
    [Benchmark] public bool InnerHtmlReplace()
    {
        var host = page.Document.GetElementById("b0");
        if (host != null) host.InnerHtml = "<span>chunk " + frame + "</span><b>bold</b>";
        frame++;
        return page.Update(time += 0.016);
    }

    /// <summary>Clearing a large container (InnerHtml = "").</summary>
    [Benchmark] public bool ClearContainer()
    {
        var body = page.Document.Body;
        string saved = body?.InnerHtml ?? "";
        if (body != null) body.InnerHtml = "";
        bool changed = page.Update(time += 0.016);
        if (body != null) body.InnerHtml = saved;
        page.Update(time += 0.016);
        return changed;
    }

    /// <summary>Animated background-size on a gradient (rebake pressure).</summary>
    [Benchmark] public bool AnimatedGradientSize()
    {
        int v = 40 + frame++ % 20;
        root.SetStyle("background-size", v + "px " + v + "px");
        return page.Update(time += 0.016);
    }

    /// <summary>Scroll with clip-path present (re-triangulation pressure).</summary>
    [Benchmark] public void ScrollClipPath()
    {
        page.Wheel(0, 60);
        page.Update(time += 0.016);
        page.Wheel(0, -60);
        page.Update(time += 0.016);
    }

    /// <summary>New glyphs every frame (atlas growth + page uploads).</summary>
    [Benchmark] public bool GlyphChurn()
    {
        var host = page.Document.GetElementById("b0");
        if (host != null) host.TextContent = "HUD " + frame++ + " ♥☀★⚑";
        return page.Update(time += 0.016);
    }

    /// <summary>Focus sweep across the whole page (LastIndexOf + paint-order walks).</summary>
    [Benchmark] public int FocusSweep()
    {
        int moved = 0;
        for (int i = 0; i < 50; i++) if (page.MoveFocus()) moved++;
        return moved;
    }
}
