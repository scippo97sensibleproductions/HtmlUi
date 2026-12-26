#nullable enable
namespace HtmlUi.Raster;

/// <summary>Result of an image comparison; percentages are 0..100, errors are 0..255.</summary>
public readonly struct DiffResult
{
    /// <summary>Share of pixels differing by more than the tolerance, 0..100.</summary>
    public double DifferentPixelPercent { get; }

    /// <summary>Mean absolute channel error over all pixels.</summary>
    public double MeanAbsoluteError { get; }

    /// <summary>Largest single-channel error.</summary>
    public int MaxError { get; }

    /// <summary>Builds a comparison result.</summary>
    public DiffResult(double differentPixelPercent, double meanAbsoluteError, int maxError)
    {
        DifferentPixelPercent = differentPixelPercent;
        MeanAbsoluteError = meanAbsoluteError;
        MaxError = maxError;
    }
}
