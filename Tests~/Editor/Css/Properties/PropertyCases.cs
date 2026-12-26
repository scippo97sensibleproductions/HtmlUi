using System.Linq;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Applies declarations the way the cascade does, for tests of single properties.</summary>
internal static class PropertyCases
{
    /// <summary>em = 20, rem = 10, viewport 1000 x 500, currentColor = opaque red.</summary>
    public static ValueContext Context { get; } = new(20f, 10f, 1000f, 500f, new Color4(1f, 0f, 0f, 1f));

    /// <summary>A style with initial values and the declaration on top.</summary>
    public static ComputedStyle Apply(string name, string value)
    {
        Assert.IsTrue(TryApply(name, value, out var style), $"{name}: {value} was refused");
        return style;
    }

    /// <summary>True when the handler accepts the value.</summary>
    public static bool Accepts(string name, string value) => TryApply(name, value, out _);

    /// <summary>The style between two values of a property.</summary>
    public static ComputedStyle Blend(string name, string from, string to, float t)
    {
        var result = Apply(name, from).Clone();
        var handler = PropertyTable.Longhands.Single(l => l.Name == name);
        handler.Blend(Apply(name, from), Apply(name, to), t, result);
        return result;
    }

    /// <summary>Applies a value to a fresh style; the handler must be registered.</summary>
    private static bool TryApply(string name, string value, out ComputedStyle style)
    {
        Assert.IsTrue(PropertyTable.TryGet(name, out var handler), $"{name} is not registered");
        style = FreshStyle();
        return handler.TryApply(style, value, Context);
    }

    /// <summary>A style with initial values whose own text is black, below a red currentColor.</summary>
    public static ComputedStyle FreshStyle()
    {
        var style = ComputedStyle.Initial(Context.CurrentColor);
        style.Color = Color4.Black;
        return style;
    }
}
