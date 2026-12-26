#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Tests that must all hold on a single element, in source order.</summary>
internal sealed class CompoundSelector
{
    /// <summary>Simple selectors in source order; all must hold.</summary>
    internal SimpleSelector[] Parts { get; }

    /// <summary>Packed specificity summed over the parts.</summary>
    internal int Specificity { get; }

    /// <summary>True when any part is :has.</summary>
    internal bool HasHas { get; }

    /// <summary>Sums specificity and the has-flag over the parts.</summary>
    internal CompoundSelector(SimpleSelector[] parts)
    {
        Parts = parts;
        int spec = 0;
        bool has = false;
        for (int i = 0; i < parts.Length; i++)
        {
            spec = Css.Specificity.Add(spec, parts[i].Specificity);
            has |= parts[i].HasHas;
        }
        Specificity = spec;
        HasHas = has;
    }

    /// <summary>Reports whether every part holds on the element.</summary>
    internal bool Matches(Element element, Element? scope, SiblingIndex? siblings)
    {
        foreach (var part in Parts)
            if (!part.Matches(element, scope, siblings)) return false;
        return true;
    }
}
