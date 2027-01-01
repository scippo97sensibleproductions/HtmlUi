#nullable enable
using System;
using System.Globalization;
using System.IO;
using HtmlUi.Raster;

namespace HtmlUi.Cli;

/// <summary>Compares two PNG renders so screenshot regressions fail in CI without opening a picture.</summary>
internal static class DiffCommand
{
    /// <summary>Prints the score, writes the visualisation with -o when asked, and fails above --fail-above percent.</summary>
    public static int Run(CommandLine line)
    {
        try
        {
            RasterImage expected = PngReader.Load(Path.GetFullPath(line.Page));
            RasterImage actual = PngReader.Load(Path.GetFullPath(line.SecondPage));
            RasterImage? diffOut = line.OutputPath.Length > 0 ? new RasterImage(expected.Width, expected.Height) : null;
            DiffResult result = ImageDiff.Compare(expected, actual, line.Tolerance, diffOut);
            if (diffOut != null) PngWriter.Save(diffOut, Path.GetFullPath(line.OutputPath));
            Console.Out.WriteLine(
                $"different {(result.DifferentPixelPercent).ToString("0.###", CultureInfo.InvariantCulture)}% "
                + $"mean {(result.MeanAbsoluteError).ToString("0.###", CultureInfo.InvariantCulture)} "
                + $"max {result.MaxError.ToString(CultureInfo.InvariantCulture)}");
            return result.DifferentPixelPercent > line.FailAbove ? 1 : 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException or ArgumentException)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
