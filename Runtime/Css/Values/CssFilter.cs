#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>The computed <c>filter</c>: an ordered list of functions; empty is <c>none</c>.</summary>
public sealed record CssFilters
{
    /// <summary>The <c>none</c> value.</summary>
    public static readonly CssFilters None = new([]);

    /// <summary>The operations in written order.</summary>
    public ImmutableArray<CssFilterOperation> Items { get; init; }

    public CssFilters(ImmutableArray<CssFilterOperation> items) => Items = items;

    /// <summary>True when no operation remains (identity amounts are kept out by the parser).</summary>
    public bool IsNone => Items.IsDefaultOrEmpty;

    /// <summary>Equality on the operation list.</summary>
    public static bool Equal(CssFilters? a, CssFilters? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Items.Length != b.Items.Length) return false;
        for (int i = 0; i < a.Items.Length; i++)
            if (!a.Items[i].Equals(b.Items[i])) return false;
        return true;
    }

    /// <summary>Hash of the operation list.</summary>
    public int Hash
    {
        get
        {
            unchecked
            {
                int hash = 17;
                foreach (var filter in Items) hash = hash * 31 + filter.GetHashCode();
                return hash;
            }
        }
    }

    /// <summary>True when a blur is among them (the rasterizer widens the layer by its radius).</summary>
    public bool HasBlur
    {
        get
        {
            foreach (var filter in Items)
                if (filter.Kind == FilterKind.Blur) return true;
            return false;
        }
    }

    /// <summary>The widest blur radius among the items, in px.</summary>
    public float MaxBlur
    {
        get
        {
            float widest = 0f;
            foreach (var filter in Items)
                if (filter.Kind == FilterKind.Blur) widest = System.Math.Max(widest, filter.Amount);
            return widest;
        }
    }
}
