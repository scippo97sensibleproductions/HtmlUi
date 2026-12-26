#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace HtmlUi.Css;

/// <summary>Parses the text of one property value.</summary>
internal delegate bool ValueParser<T>(string text, in ValueContext context, [MaybeNullWhen(false)] out T value);

/// <summary>A longhand of type T, described by where the value is stored and how its text is read.</summary>
internal sealed class Longhand<T>(string name, Func<ComputedStyle, T> get, Action<ComputedStyle, T> set, ValueParser<T> parse)
    : LonghandHandler(name)
{
    /// <summary>How to mix two values. Without it the value switches halfway and counts as not animatable.</summary>
    public Func<T, T, float, T>? Mix { private get; init; }

    /// <summary>True when a Mix function makes the value blendable.</summary>
    public override bool IsAnimatable => Mix != null;

    /// <summary>Equality used to tell whether the value changed (default for floats/structs).</summary>
    public IEqualityComparer<T> Comparer { private get; init; } = EqualityComparer<T>.Default;

    /// <summary>Parses the text and stores it; the target is untouched when parsing fails.</summary>
    public override bool TryApply(ComputedStyle target, string value, in ValueContext context)
    {
        if (!parse(value, context, out var parsed)) return false;
        set(target, parsed);
        return true;
    }

    public override void Copy(ComputedStyle from, ComputedStyle to) => set(to, get(from));

    public override bool AreEqual(ComputedStyle a, ComputedStyle b) => Comparer.Equals(get(a), get(b));

    /// <summary>Blends through Mix when available; otherwise switches halfway (ends are exact).</summary>
    public override void Blend(ComputedStyle from, ComputedStyle to, float t, ComputedStyle target)
    {
        set(target, Mix != null && t != 0f && t != 1f ? Mix(get(from), get(to), t) : get(t < 0.5f ? from : to));
    }
}
