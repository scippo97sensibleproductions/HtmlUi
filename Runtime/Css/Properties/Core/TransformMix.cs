#nullable enable
using System.Linq;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace HtmlUi.Css;

/// <summary>Mixes two transform lists for animations.</summary>
internal static class TransformMix
{
    /// <summary>Lists with the same kinds of functions mix one by one, none counts as functions without effect; other lists switch halfway.</summary>
    public static ImmutableArray<TransformFunction> Blend(ImmutableArray<TransformFunction> from, ImmutableArray<TransformFunction> to, float t)
    {
        if (from.Length == 0) from = [.. to.Select(static f => f.WithoutEffect)];
        if (to.Length == 0) to = [.. from.Select(static f => f.WithoutEffect)];
        if (!HaveSameKinds(from, to)) return t < 0.5f ? from : to;
        var result = new TransformFunction[from.Length];
        for (int i = 0; i < result.Length; i++) result[i] = from[i].MixWith(to[i], t);
        return ImmutableCollectionsMarshal.AsImmutableArray(result);
    }

    /// <summary>True when both lists hold the same function kinds in the same order.</summary>
    private static bool HaveSameKinds(ImmutableArray<TransformFunction> a, ImmutableArray<TransformFunction> b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i].GetType() != b[i].GetType()) return false;
        return true;
    }
}
