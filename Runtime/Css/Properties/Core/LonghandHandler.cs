#nullable enable
namespace HtmlUi.Css;

/// <summary>A property that stands for one value of a computed style.</summary>
internal abstract class LonghandHandler(string name) : PropertyHandler(name)
{
    /// <summary>Position in <see cref="PropertyTable.Longhands"/>, which is also the order of application.</summary>
    public int Index { get; internal set; }

    /// <summary>Copies this property's value from one style to another.</summary>
    public abstract void Copy(ComputedStyle from, ComputedStyle to);

    /// <summary>True when both styles hold the same value of this property.</summary>
    public abstract bool AreEqual(ComputedStyle a, ComputedStyle b);

    /// <summary>Writes the value between two styles; t may leave 0..1 when an easing overshoots.</summary>
    public abstract void Blend(ComputedStyle from, ComputedStyle to, float t, ComputedStyle target);
}
