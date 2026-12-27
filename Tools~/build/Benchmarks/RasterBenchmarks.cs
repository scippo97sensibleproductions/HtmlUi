#nullable enable
using BenchmarkDotNet.Attributes;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Raster;

namespace HtmlUi.Benchmarks;

/// <summary>Software rasteriser + PNG encode: the CPU reference path (triangle loop, CRC, deflate).</summary>
[MemoryDiagnoser]
public class RasterBenchmarks
{
    [Params(200, 1000)] public int Elements;
    [Params(960, 1920)] public int Width;
    private UiPage page = null!;
    private RasterImage target = null!;
    private BenchTextures textures = null!;

    [GlobalSetup]
    public void Setup()
    {
        var loader = new MemoryLoader().Add("bench.html", Pages.Page(Elements));
        page = UiPage.Load("bench.html", loader, new NoImages());
        page.SetViewport(Width, Width * 9 / 16);
        page.Update(0);
        textures = new BenchTextures(page.Atlas, page.Baked);
        target = new RasterImage(Width, Width * 9 / 16);
    }

    [Benchmark] public RasterImage RenderFrame()
    {
        new SoftwareRasterizer().Render(page.DisplayList, textures, target, Color4.Black);
        return target;
    }

    [Benchmark] public byte[] EncodePng() => PngWriter.Encode(target);
}
