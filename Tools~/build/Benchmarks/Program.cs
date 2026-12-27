#nullable enable
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

namespace HtmlUi.Benchmarks;

/// <summary>Entry point. Usage: HtmlUi.Benchmarks --filter PATTERN --job Dry|Short|Long --list.
/// Report-only by design: results are written under BenchmarkDotNet.Artifacts and never fail a build.
/// In-process execution: the layer DAG uses DisableTransitiveProjectReferences, so generated
/// benchmark projects cannot resolve HtmlUi.Dom/Css/Engine references.</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (System.Array.IndexOf(args, "--list") >= 0)
        {
            foreach (var t in new[]
            {
                typeof(ParseBenchmarks), typeof(CascadeBenchmarks), typeof(LayoutBenchmarks),
                typeof(PaintBenchmarks), typeof(RasterBenchmarks), typeof(TextBenchmarks),
                typeof(InputBenchmarks), typeof(EndToEndBenchmarks),
                typeof(HeavyBenchmarks), typeof(HuntingBenchmarks),
            })
                System.Console.WriteLine(t.FullName);
            return 0;
        }
        var config = ManualConfig.Create(DefaultConfig.Instance)
            .AddJob(Job.InProcess);
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
        return 0;
    }
}
