#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Dom;

namespace HtmlUi.Benchmarks;

/// <summary>DOM/CSS parsing: the entry cost of every page.</summary>
[MemoryDiagnoser]
public class ParseBenchmarks
{
    [Params(100, 1000, 5000)] public int Elements;
    private string page = "";
    private string css = "";

    [GlobalSetup]
    public void Setup()
    {
        page = Pages.Page(Elements);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 200; i++) sb.Append(".r").Append(i).Append("{margin:").Append(i % 7).Append("px;color:#33").Append(i % 10).Append("9}");
        css = sb.ToString();
    }

    [Benchmark] public Document ParseHtml() => HtmlParser.Parse(page, "bench.html", new DiagnosticBag());

    [Benchmark] public HtmlUi.Css.Stylesheet ParseCss() => HtmlUi.Css.CssParser.Parse(css, "bench.css", 1, new DiagnosticBag());

    [Benchmark] public Document ParseDeep() => HtmlParser.Parse(Pages.Deep(128), "deep.html", new DiagnosticBag());

    [Benchmark] public Document ParseWide() => HtmlParser.Parse(Pages.Wide(Elements), "wide.html", new DiagnosticBag());
}
