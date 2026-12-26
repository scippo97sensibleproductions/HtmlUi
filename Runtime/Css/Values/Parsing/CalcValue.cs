#nullable enable
namespace HtmlUi.Css;

/// <summary>One intermediate calc() result: either a plain number or a px-plus-percent length.</summary>
internal readonly struct CalcValue(float px, float percent, float unitless, bool isNumber)
{
    /// <summary>Pixel part of a length (already unit-converted).</summary>
    public float Px { get; } = px;

    /// <summary>Percent part of a length (50 means 50%).</summary>
    public float Percent { get; } = percent;

    /// <summary>Value of a plain number operand.</summary>
    public float Unitless { get; } = unitless;

    /// <summary>True for a plain number, false for a length.</summary>
    public bool IsNumber { get; } = isNumber;

    /// <summary>A plain unitless operand.</summary>
    public static CalcValue Number(float value) => new CalcValue(0f, 0f, value, true);

    /// <summary>A length operand in px plus percent.</summary>
    public static CalcValue Length(float px, float percent) => new CalcValue(px, percent, 0f, false);
}
