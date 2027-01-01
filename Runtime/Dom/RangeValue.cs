#nullable enable
using System;
using System.Globalization;

namespace HtmlUi.Dom;

/// <summary>The value of a slider or progress bar with its limits. A step of 0 stands for step="any".</summary>
public readonly record struct RangeValue(double Min, double Max, double Step, double Value)
{
    private const int MaxDecimals = 6;

    /// <summary>Reads min, max, step and value of an element, with the defaults of HTML for what is missing or malformed.</summary>
    public static RangeValue Of(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        bool isProgress = element.TagName == "progress";
        bool isMeter = element.TagName == "meter";
        double min = FormControls.NumberOf(element, "min") ?? 0, max = Math.Max(FormControls.NumberOf(element, "max") ?? (isProgress || isMeter ? 1 : 100), min);
        double step = isProgress || isMeter || string.Equals(element.GetAttribute("step")?.Trim(), "any", StringComparison.OrdinalIgnoreCase) ? 0 : FormControls.NumberOf(element, "step") is > 0 and { } given ? given : 1;
        double value = FormControls.NumberOf(element, "value") ?? (isProgress || isMeter ? min : min + (max - min) / 2);
        return new RangeValue(min, max, step, min).WithValue(value);
    }

    /// <summary>Where the value is between the minimum (0) and the maximum (1). Extreme bounds that overflow to Infinity give 0.</summary>
    public double Fraction
    {
        get
        {
            if (!(Max > Min)) return 0;
            double span = Max - Min;
            double f = double.IsFinite(span) && span > 0 ? (Value - Min) / span : 0;
            return double.IsFinite(f) ? Math.Clamp(f, 0, 1) : 0;
        }
    }

    /// <summary>The value as attribute text, without the noise of binary fractions.</summary>
    public string Text => (Math.Round(Value, MaxDecimals) + 0.0).ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>The nearest value that the limits and the step allow; halfway goes up.</summary>
    public RangeValue WithValue(double value)
    {
        if (double.IsNaN(value)) return this;
        double inside = Math.Clamp(value, Min, Max);
        if (Step == 0) return this with { Value = inside };
        if (!double.IsFinite(inside) || !double.IsFinite(Step)) return this with { Value = inside };
        double steps = Math.Min(Math.Floor((inside - Min) / Step + 0.5), Math.Floor((Max - Min) / Step + 1e-9));
        double snapped = Min + steps * Step;
        return this with { Value = double.IsFinite(snapped) ? Math.Min(snapped, Max) : inside };
    }

    /// <summary>Sets the value from a fraction between min and max, clamped and step-snapped.</summary>
    public RangeValue WithFraction(double fraction) => WithValue(Min + Math.Clamp(fraction, 0, 1) * (Max - Min));

    /// <summary>Moves by steps; without a step size, one is a hundredth of the range.</summary>
    public RangeValue StepBy(int count) => WithValue(Value + count * (Step > 0 ? Step : (Max - Min) / 100));
}
