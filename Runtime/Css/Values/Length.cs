#nullable enable

namespace HtmlUi.Css;

/// <summary>A CSS length as px + percent-of-basis, so calc() and percentages share one representation.</summary>
public readonly record struct Length(LengthKind Kind, float Px, float Percent)
{
    /// <summary>The <c>auto</c> keyword: the layout rules of the property decide the size.</summary>
    public static Length Auto => new(LengthKind.Auto, 0f, 0f);

    /// <summary>The <c>none</c> keyword: no limit (min/max) or no value, depending on the property.</summary>
    public static Length None => new(LengthKind.None, 0f, 0f);

    /// <summary>A plain zero length.</summary>
    public static Length Zero => new(LengthKind.Value, 0f, 0f);

    /// <summary>True for the <c>auto</c> keyword.</summary>
    public bool IsAuto => Kind == LengthKind.Auto;

    /// <summary>Creates a pure px length.</summary>
    public static Length FromPx(float px) => new(LengthKind.Value, px, 0f);

    /// <summary>Creates a pure percent length; 50 means 50%.</summary>
    public static Length FromPercent(float percent) => new(LengthKind.Value, 0f, percent);

    /// <summary>Resolves against a basis; non-value kinds yield the fallback so callers never special-case them.</summary>
    public float Resolve(float basis, float fallback)
    {
        if (Kind != LengthKind.Value) return fallback;
        // An unknown (NaN) basis only matters to percentages.
        return Percent == 0f ? Px : Px + Percent / 100f * basis;
    }
}
