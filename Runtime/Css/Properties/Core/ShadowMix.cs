#nullable enable
using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace HtmlUi.Css;

/// <summary>Blends two shadow lists for animations, filling the shorter list with transparent zero shadows.</summary>
internal static class ShadowMix
{
    /// <summary>Mixes shadows pairwise; a pair with different inset flags switches halfway instead of blending.</summary>
    public static ImmutableArray<Shadow> Mix(ImmutableArray<Shadow> a, ImmutableArray<Shadow> b, float t)
    {
        int count = Math.Max(a.Length, b.Length);
        if (count == 0) return [];
        if (a.Length == 0) return MixFromEmpty(b, t, fromIsEmpty: true);
        if (b.Length == 0) return MixFromEmpty(a, t, fromIsEmpty: false);
        var result = new Shadow[count];
        for (int i = 0; i < count; i++)
        {
            Shadow sa = i < a.Length ? a[i] : Zero(b[i].Inset);
            Shadow sb = i < b.Length ? b[i] : Zero(a[i].Inset);
            result[i] = sa.Inset != sb.Inset
                ? (t < 0.5f ? sa : sb)
                : new Shadow
                {
                    OffsetX = MixFloat(sa.OffsetX, sb.OffsetX, t),
                    OffsetY = MixFloat(sa.OffsetY, sb.OffsetY, t),
                    Blur = Math.Max(0f, MixFloat(sa.Blur, sb.Blur, t)),
                    Spread = MixFloat(sa.Spread, sb.Spread, t),
                    Color = Css.Mix.Color(sa.Color, sb.Color, t),
                    Inset = sa.Inset,
                };
        }
        return ImmutableCollectionsMarshal.AsImmutableArray(result);
    }

    /// <summary>Fades a shadow list in from (or out to) nothing; at the ends the list is returned or emptied as-is.</summary>
    private static ImmutableArray<Shadow> MixFromEmpty(ImmutableArray<Shadow> nonEmpty, float t, bool fromIsEmpty)
    {
        // The empty end is the empty list; the other end stays as it is.
        if (fromIsEmpty ? t >= 1f : t <= 0f) return nonEmpty;
        if (fromIsEmpty ? t <= 0f : t >= 1f) return [];
        var result = new Shadow[nonEmpty.Length];
        for (int i = 0; i < nonEmpty.Length; i++)
        {
            Shadow s = nonEmpty[i];
            Shadow zero = Zero(s.Inset);
            Shadow a = fromIsEmpty ? zero : s;
            Shadow b = fromIsEmpty ? s : zero;
            result[i] = new Shadow
            {
                OffsetX = MixFloat(a.OffsetX, b.OffsetX, t), OffsetY = MixFloat(a.OffsetY, b.OffsetY, t),
                Blur = Math.Max(0f, MixFloat(a.Blur, b.Blur, t)), Spread = MixFloat(a.Spread, b.Spread, t),
                Color = Css.Mix.Color(a.Color, b.Color, t), Inset = s.Inset,
            };
        }
        return ImmutableCollectionsMarshal.AsImmutableArray(result);
    }

    private static float MixFloat(float a, float b, float t) => a + (b - a) * t;

    private static Shadow Zero(bool inset) => new() { Color = Color4.Transparent, Inset = inset };
}
