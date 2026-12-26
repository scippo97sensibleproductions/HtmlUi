#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>Compares arrays by their items.</summary>
internal sealed class ListComparer<T>(Func<T, T, bool> areEqual) : IEqualityComparer<ImmutableArray<T>>
{
    /// <summary>Element-wise equality; identical array instances are equal at once.</summary>
    public bool Equals(ImmutableArray<T> a, ImmutableArray<T> b)
    {
        if (a == b) return true;
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (!areEqual(a[i], b[i])) return false;
        return true;
    }

    public int GetHashCode(ImmutableArray<T> list) => list.Length;
}
