#nullable enable
using System;

namespace HtmlUi.Raster;

/// <summary>Result of an image comparison; percentages are 0..100, errors are 0..255.</summary>
public readonly struct DiffResult : IEquatable<DiffResult>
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

    /// <summary>Field-wise equality.</summary>
    public bool Equals(DiffResult other)
        => DifferentPixelPercent.Equals(other.DifferentPixelPercent) && MeanAbsoluteError.Equals(other.MeanAbsoluteError) && MaxError == other.MaxError;

    /// <summary>Field-wise equality.</summary>
    public override bool Equals(object? obj) => obj is DiffResult other && Equals(other);

    /// <summary>Hash from the fields.</summary>
    public override int GetHashCode() => HashCode.Combine(DifferentPixelPercent, MeanAbsoluteError, MaxError);

    /// <summary>Field-wise equality.</summary>
    public static bool operator ==(DiffResult left, DiffResult right) => left.Equals(right);

    /// <summary>Field-wise inequality.</summary>
    public static bool operator !=(DiffResult left, DiffResult right) => !left.Equals(right);
}
