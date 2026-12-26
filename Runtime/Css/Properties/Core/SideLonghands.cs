#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>Makes the four longhands of a property that has a value per side.</summary>
internal static class SideLonghands
{
    /// <summary>Creates one longhand; side is the word top, right, bottom or left for its name and texts.</summary>
    internal delegate LonghandHandler Factory<T>(string side, Func<ComputedStyle, T> get, Action<ComputedStyle, T> set);

    /// <summary>The longhands in the order top, right, bottom, left.</summary>
    public static LonghandHandler[] Of<T>(Func<ComputedStyle, Edges<T>> get, Action<ComputedStyle, Edges<T>> set, Factory<T> create) =>
    [
        create("top", s => get(s).Top, (s, v) => set(s, get(s) with { Top = v })),
        create("right", s => get(s).Right, (s, v) => set(s, get(s) with { Right = v })),
        create("bottom", s => get(s).Bottom, (s, v) => set(s, get(s) with { Bottom = v })),
        create("left", s => get(s).Left, (s, v) => set(s, get(s) with { Left = v })),
    ];
}
